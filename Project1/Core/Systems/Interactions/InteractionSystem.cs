using Microsoft.VisualBasic;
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
    }

    private static void OnInteractionResult(InteractionResultEvent e)
    {
        var interaction = e.Actor.Work.Interaction;
        ArgumentNullException.ThrowIfNull(interaction);
        interaction.Finish(e.Success);
    }

    private static void OnInteractionFinishing(InteractionFinishingEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var interaction = actor.Work.Interaction;
        ArgumentNullException.ThrowIfNull(interaction);
        interaction.Stop();
    }

    private static void OnInteractionStarting(InteractionStartingEvent e)
    {
        var world = e.World;
        var actor = world.Resolve<Actor>(e.ActorId);
        e.Target.World = world;
        actor.Work.Perform(e.InteractionDef, e.Target, e.Count);
    }

    internal static void Perform(Actor actor, InteractionDef interaction, InteractionTarget target, int count = -1)
    {
        if (actor.Net.IsClient)
            throw new Exception();
        actor.World.Events.Post(new InteractionStartingEvent((StaticWorld)actor.World, actor.RefId, interaction, target, count));
    }

    internal static void Succeed(Actor actor)
        => Finish(actor, true);

    internal static void Fail(Actor actor)
        => Finish(actor, false);

    internal static void Cancel(Actor actor)
        => Finish(actor, null);

    static void Finish(Actor actor, bool? result)
    {
        actor.World.Events.Post(new InteractionResultEvent(actor, result));
        actor.World.Events.Post(new InteractionFinishingEvent((StaticWorld)actor.World, actor.RefId));
    }
}
