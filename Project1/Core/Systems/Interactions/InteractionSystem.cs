using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.Interactions;

[EnsureStaticCtorCall]
internal static class InteractionSystem
{
    static InteractionSystem()
    {
        Registry.Register<InteractionStartingEvent>(OnInteractionStarting);
        Registry.Register<InteractionFinishingEvent>(OnInteractionFinishing);
        Registry.Register<InteractionResultEvent>(OnInteractionResult);
        Registry.Register<InteractionTickEvent>(OnInteractionTick);
        Registry.Register<InteractionContactEvent>(OnInteractionContact);
    }

    internal static void Cancel(Actor actor)
        => Finish(actor, null);
    internal static void Fail(Actor actor)
        => Finish(actor, false);
    internal static void OnMainHandContact(Interaction interaction)
        => interaction.Actor.World.Events.Post(new InteractionContactEvent(interaction));
    internal static void Perform(Actor actor, InteractionDef interaction, InteractionTarget target, int count = -1)
    {
        actor.World.Events.Post(new InteractionStartingEvent((StaticWorld)actor.World, actor.RefId, interaction, target, count));
    }
    internal static void Succeed(Actor actor)
        => Finish(actor, true);
    internal static void Tick(Interaction interaction)
        => interaction.Actor.World.Events.Post(new InteractionTickEvent(interaction));

    static void Finish(Actor actor, bool? result)
    {
        if (actor.Work.Interaction is null)
            return;

        if (result.HasValue)
            actor.World.Events.Post(new InteractionResultEvent(actor, result.Value));

        actor.World.Events.Post(new InteractionFinishingEvent((StaticWorld)actor.World, actor.RefId));
    }
    private static void OnInteractionContact(InteractionContactEvent e)
        => OnMainHandContactInternal(e.Interaction);
    private static void OnInteractionFinishing(InteractionFinishingEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var interaction = actor.Work.Interaction;
        ArgumentNullException.ThrowIfNull(interaction);
        interaction.Stop();
    }
    private static void OnInteractionResult(InteractionResultEvent e)
    {
        var interaction = e.Actor.Work.Interaction;
        ArgumentNullException.ThrowIfNull(interaction);
        interaction.OnResult(e.Success);
    }
    private static void OnInteractionStarting(InteractionStartingEvent e)
    {
        var world = e.World;
        var actor = world.Resolve<Actor>(e.ActorId);
        e.Target.World = world;
        actor.Work.Perform(e.InteractionDef, e.Target, e.Count);
    }
    private static void OnInteractionTick(InteractionTickEvent e)
    {
        var i = e.Interaction;

        if (i.Def.Worker.HasFailed(i))
        {
            Fail(i.Actor);
            return;
        }

        if (i.Def.Worker.HasSucceeded(i) ||
            i.Def.Worker.Controller.IsFinished(i))
            Succeed(i.Actor);
    }
    static void OnMainHandContactInternal(Interaction i)
    {
        var actor = i.Actor;
        var def = i.Def;

        if (!i.CanPerform())
        {
            Fail(i.Actor);
            return;
        }

        i.CalculateWork(out var tool, out var work, out var speed);
        work = (int)WorkSystem.GetFinalWorkAmount(actor, def.ToolUse);
        if (i.WillFinish(work) && !i.CanFinish())
        {
            Fail(actor);
            return;
        }
        var skill = i.Context.Skill;
        i.AddWork(work);
        i.DegradeTool();
        i.TotalWorkApplied += work;

        i.SetNextSwingSpeed(speed);
        if (skill is not null)
        {
            if (def.SkillIncrease == SkillIncreaseType.OnWorkApplied)
                SkillSystem.SkillUp(actor, skill, work);

            var energyConsumption = i.GetEnergyConsumption();// work, actor.Skills[skill].Level);

            // "transfer" energy from stamina to strength
            actor.Attributes.ApplyDelta(AttributeDefOf.Strength, energyConsumption);
            ResourcesSystem.RequestApplyDelta(actor, ResourceDefOf.Stamina, -energyConsumption, null);
        }
        // i moved the multiplication with the stamina threshold to inside the workspeed stat formula

        if (!i.Progress.IsFinished)
            return;

        if (skill is not null && def.SkillIncrease == SkillIncreaseType.OnFinish)
            SkillSystem.SkillUp(actor, skill, (int)i.TotalWorkApplied);
    }

    [NetworkReplicate]
    internal record struct InteractionStartingEvent(StaticWorld World,
                                                EntityRefId ActorId,
                                                InteractionDef InteractionDef,
                                                InteractionTarget Target,
                                                int Count)
    : IWorldEvent, IAuthoritative, ISerializableNewNew<InteractionStartingEvent>
    {
        public static InteractionStartingEvent Create(IDataReader r)
            => new()
            {
                ActorId = r.ReadEntityRefId(),
                InteractionDef = r.ReadDef<InteractionDef>(),
                Target = InteractionTarget.Create(r),
                Count = r.ReadInt32()
            };
        public readonly IDataWriter Write(IDataWriter w)
            => w.Write(this.ActorId)
                .Write(this.InteractionDef)
                .Write(this.Target)
                .Write(this.Count);
    }
    [NetworkReplicate]
    internal record struct InteractionFinishingEvent(StaticWorld World, EntityRefId ActorId)
        : IWorldEvent, IAuthoritative, ISerializableNewNew<InteractionFinishingEvent>
    {
        public static InteractionFinishingEvent Create(IDataReader r)
            => new()
            {
                ActorId = r.ReadEntityRefId(),
            };
        public readonly IDataWriter Write(IDataWriter w)
            => w.Write(this.ActorId);
    }
    internal record struct InteractionResultEvent(Actor Actor, bool Success) : IEventPayload, IAuthoritative;
    internal record struct InteractionTickEvent(Interaction Interaction) : IEventPayload, IAuthoritative;
    record struct InteractionContactEvent(Interaction Interaction) : IEventPayload, IAuthoritative;
}
