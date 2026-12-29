using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Framework;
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
    {
        e.Interaction.OnMainHandContact();
    }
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
}
