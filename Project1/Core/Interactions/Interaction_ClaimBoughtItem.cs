using Project1.Core.Systems.Inventory;
using Project1.Core.Towns.Services.Shops;

namespace Project1.Core.Interactions;

sealed class Interaction_ClaimBoughtItem : InteractionWorker<Interaction_ClaimBoughtItem.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal sealed class Context : InteractionContext
    {
        internal ServiceRequest_Shop Transaction 
            => field ??= this.Actor.Map!.Town.Shops.GetTransactionBySeller(this.Actor);
    }

    internal override void OnSuccess(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        var item = ctx.Target.Entity!;
        actor.Inventory.HaulNew(item, item.StackSize);
        var manager = actor.AI.State.ItemPreferences;
        manager.TryCommitNew(item);
        actor.Map!.Town.Shops.FinishTransaction(actor);
    }
}
