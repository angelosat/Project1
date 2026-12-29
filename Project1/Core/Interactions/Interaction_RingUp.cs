using Project1.Core.Systems.Inventory;
using Project1.Core.Towns.Services.Shops;

namespace Project1.Core.Interactions;

sealed class Interaction_RingUp : InteractionWorker<Interaction_RingUp.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    protected override bool CanFinish(Context ctx) => this.CanPerform(ctx);
    protected override bool CanPerform(Context ctx) => !((Context)ctx).Transaction.IsFailed;

    internal override void OnSuccess(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        var global = ctx.Target.Global;
        var count = ctx.Count;
        var typedCtx = (Context)ctx;
        var item = ctx.Target.Entity;
        actor.Inventory.HaulNew(item, item.StackSize);
        actor.Map.Town.Shops.RingUp(actor, item);
    }

    internal sealed class Context : InteractionContext
    {
        //internal int? Price => field ??= this.Actor.World.Get(this.Transaction.Item).GetValueTotal();
        internal int? Price => field ??= this.Actor.Map.Town.Shops.GetPrice(this.Transaction.Item)!.Value;
        public override float ProgressBarPercentage => 0;
        internal ServiceRequest_Shop Transaction => field ??= this.Actor.Map.Town.Shops.GetTransactionBySeller(this.Actor);
    }
}
