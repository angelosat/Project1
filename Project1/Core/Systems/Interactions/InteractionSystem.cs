using Microsoft.VisualBasic;
using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace Project1.Core.Systems.Interactions;

[EnsureStaticCtorCall]
internal static class InteractionSystem
{
    static InteractionSystem()
    {
        Registry.Register<InteractionStartingEvent>(OnInteractionStarting);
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

    internal static void Finish(Actor actor)
    {
        if (actor.Net.IsClient)
            throw new Exception();
        actor.World.Events.Post(new InteractionFinishingEvent((StaticWorld)actor.World, actor.RefId));
    }
}
