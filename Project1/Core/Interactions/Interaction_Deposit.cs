using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Interactions;

sealed class Interaction_Deposit : InteractionWorker<Interaction_Deposit.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    protected override bool CanFinish(Context ctx) => this.CanPerform(ctx);
    protected override bool CanPerform(Context ctx) => ctx.Chunk.IsSolid(ctx.CellIndex);

    internal override void OnSuccess(Interaction i)
    {
        InteractionHelpers.DepositResource(i);
    }

    internal sealed class Context : InteractionContext
    {
        IntVec3 CellGlobal => this.Target.Global.ToCell().Below;
        internal int CellIndex => this.CellGlobal.ToCellIndex();
        internal Chunk Chunk => field ??= this.Target.Map.GetChunk(this.CellGlobal);
    }
}
