using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Interactions;

sealed class Interaction_SwapItem : InteractionWorker<Interaction_SwapItem.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    protected override bool CanFinish(Context ctx) => this.CanPerform(ctx);
    protected override bool CanPerform(Context ctx) => ((Context)ctx).Chunk.IsSolid(((Context)ctx).CellIndex);

    internal override void OnSuccess(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        InteractionHelpers.TrySwapHauledItem(actor, ctx.Target.Entity, ctx.Count);
    }

    internal sealed class Context : InteractionContext
    {
        IntVec3 CellGlobal => this.Target.Global.ToCell().Below;
        internal int CellIndex => this.CellGlobal.ToCellIndex();
        internal Chunk Chunk => field ??= this.Target.Map!.GetChunk(this.CellGlobal);
    }
}
