using Project1.Core.Blocks;
using Project1.Core.Helpers;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Systems.Plants
{
    internal class InteractionPlantLogic : InteractionLogic
    {
        class Context : InteractionContext
        {
            //Cell _cell;
            //internal Cell Cell => this._cell ??= this.Target.Cell;
            Chunk Chunk => field ??= this.Target.Map.GetChunk(this.Target.Global.ToCell());
            int? Index => field ??= this.Target.Global.ToCell().ToCellIndex();
            internal BlockDef Block => field ??= this.Chunk.GetBlockDef(this.Index.Value);
        }
        protected override InteractionContext CreateContextInt() => new Context();
        public override bool CanPerform(InteractionContext ctx)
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
    }
}
