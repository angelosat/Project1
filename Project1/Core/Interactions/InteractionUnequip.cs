using Project1.Core.Systems.Inventory;

namespace Project1.Core.Interactions;

sealed class Interaction_Unequip : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal override void OnSuccess(Interaction i)
    {
        var a = i.Context.Actor;
        if (a.Net.IsClient)
            return;
        var t = i.Context.Target;
        a.Inventory.Unequip(t.Object);
    }
}
