using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Core.Systems.Interactions;

namespace Project1.Core.Towns.AI;

sealed class Interaction_Depart : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.Instant;
    internal override void OnStart(Interaction i)
    {
        var a = i.Actor;
        // TODO make this interaction authoritative and create a actoreneteredoffmap event to replicate to clients
        if (a.Net.IsClient)
            return;
        var world = a.World as StaticWorld;
        world.Space.PlaceAt(a, 0);
        //i.OnResult(true); // wtf
        InteractionSystem.Succeed(a);
    }
}
