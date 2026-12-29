using Project1.Core.Blocks;
using Project1.Core.Helpers;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Systems.Plants;

sealed class Interaction_Plant : InteractionWorker<Interaction_Plant.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    protected override bool CanPerform(Context ctx)
    {
        if (ctx.Block != BlockDefOf.Farmland)
            return false;
        return true;
    }

    internal override void OnSuccess(Interaction i)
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
