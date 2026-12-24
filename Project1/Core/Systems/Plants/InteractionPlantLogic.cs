using Project1.Core.Blocks;
using Project1.Core.Helpers;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Systems.Plants;

sealed class InteractionPlantLogic : InteractionWorker<InteractionPlantLogic.Context>
{
    protected override bool CanPerform(Context ctx)
    {
        var typedctx = (Context)ctx;
        //if (typedctx.Cell.Block.BlockDef != BlockDefOf.Farmland)
        if (typedctx.Block != BlockDefOf.Farmland)
            return false;
        return true;
        //return ctx.Actor.Map.Town.GrowingManager.IsValidPlantingTarget(ctx.Target.Global);
    }

    internal override void OnFinish(Interaction i)
    {
        InteractionHelpers.TryDepositCarriedItemInsideBlockOrSpawn(i);
    }

    internal sealed class Context : InteractionContext
    {
        internal BlockDef Block => field ??= this.Chunk.GetBlockDef(this.Index.Value);
        Chunk Chunk => field ??= this.Target.Map!.GetChunk(this.Target.Global.ToCell());
        int? Index => field ??= this.Target.Global.ToCell().ToCellIndex();
    }
}
