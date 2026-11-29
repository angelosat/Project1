using Project1.Core.Interactions;
using Project1.Core.Systems.Resources;

namespace Project1.Core.Towns.Services.Shops;
internal sealed class InteractionWaitingService : InteractionLogic
{
    sealed class Context : InteractionContext
    {
        internal ServiceRequest_Shop Transaction => field ??= this.Actor.Map.Town.Shops.GetTransaction(this.Actor);
        internal IResourceView Patience => field ??= this.Actor.Resources.View(ResourceDefOf.Patience);
        internal override float GetPercentage(Interaction i) => ((Context)i.Context).Patience.Percentage;
        //public override float ProgressBarPercentage => this.Transaction?.WaitingForPayment ?? false ? 1 : 0;
    }

    protected override InteractionContext CreateContextInt()
        => new Context();

    public override bool CanPerform(InteractionContext ctx)
    {
        var typedCtx = (Context)ctx;
        typedCtx.Transaction.Tick();
        if (typedCtx.Transaction.IsFailed)
            return false;
        if (typedCtx.Transaction.IsVendorWaitingPayment)
            return false;
        if (typedCtx.Transaction.IsPaidFor)
            return false;
        return true;
    }

    internal override void OnTick(Interaction i)
            => i.Actor.Resources.ApplyAccumulatorDelta(ResourceDefOf.Patience, -.01f);

    internal override bool HasSucceeded(Interaction i)
    {
        var typedCtx = (Context)i.Context;
        if (typedCtx.Transaction.IsVendorWaitingPayment)
            return true;
        if (typedCtx.Transaction.IsPaidFor)
            return true;
        return false;
    }

    internal override bool HasFailed(Interaction i)
    {
        var typedCtx = (Context)i.Context;
        if (typedCtx.Patience.Percentage <= 0)
            return true;
        if (typedCtx.Transaction.IsFailed)
            return true;
        return false;
    }
}
