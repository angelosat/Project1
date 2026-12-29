using Project1.Core.Entities;
using Project1.Core.Systems.Inventory;
using Project1.Core.Towns.Services.Shops;
using System;

namespace Project1.Core.Interactions;

sealed class Interaction_PayTransaction : InteractionWorker<Interaction_PayTransaction.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    protected override bool CanFinish(Context ctx) => this.CanPerform(ctx);
    protected override bool CanPerform(Context ctx) => !ctx.Transaction.IsFailed;

    internal override void OnSuccess(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        var global = ctx.Target.Global;
        var count = ctx.Count;
        var hauled = actor.Hauled;
        var typedCtx = (Context)ctx;
        ArgumentNullException.ThrowIfNull(hauled);
        if (hauled.Def != ItemDefOf.Coins || hauled.StackSize < typedCtx.Price)
            throw new InvalidOperationException(); // or cancel transaction safely
        InteractionHelpers.TryDepositCarriedItemInsideBlockOrSpawn(actor, global, count);
        actor.Map.Town.Shops.MarkPaid(actor, hauled);
    }

    internal sealed class Context : InteractionContext
    {
        internal int? Price => field ??= this.Actor.World.Resolve(this.Transaction.Item).GetValueTotal();
        public override float ProgressBarPercentage => 0;
        internal ServiceRequest_Shop Transaction => field ??= this.Actor.Map.Town.Shops.GetTransaction(this.Actor);
    }
}
