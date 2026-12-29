using Project1.Core.Systems.Inventory;

namespace Project1.Core.Interactions;

sealed class Interaction_Haul : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Context.Actor;
        if (actor.Net.IsClient) 
            return;
        var target = i.Context.Target;
        var count = i.Context.Count;
        InventorySystem.Carry(actor, target.Entity!, count);
    }
}
