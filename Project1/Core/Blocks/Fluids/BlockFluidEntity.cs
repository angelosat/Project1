using Project1.Core.Blocks;
using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core
{
    class BlockFluidEntity : BlockEntity
    {
        int FlowTimer;

        public BlockFluidEntity(BlockDef def, IntVec3 originGlobal)
                : base(def, originGlobal)
        {
        }

        public override void Tick(MapBase m, IntVec3 global)
        {
            var map = this.Map;
            var current = global;
            //var cell = m.GetCell(global);
            //var mat = cell.Material;
            var mat = map.GetMaterial(global, out var chunk, out var index);
            var visc = mat.Viscosity;
            if (this.FlowTimer++ <= visc)
                return;
            /// flow downwards
            var below = current.Below;
            //var belowBlock = this.Map.GetBlock(below);
            var belowBlock = chunk.GetBlock(index);
            if (belowBlock == BlockDefOf.Air.Block)
            {
                //Block.Place(BlockDefOf.Fluid.Block, map, below, mat, 1, 0, 0);
                this.Map.SetBlock(below, BlockDefOf.Fluid, mat, 1);
            }
            else
            {
                //foreach (var n in global.GetAdjacentHorLazy())
                foreach (var offset in IntVec3.AdjacentIntVec3)
                {
                    var n = global + offset;
                    var nblock = this.Map.GetBlock(n, out _, out _);
                    if (nblock != BlockDefOf.Air.Block)
                        continue;
                    //Block.Place(BlockDefOf.Fluid.Block, map, n, mat, 0, 0, 0);
                    this.Map.SetBlock(n, BlockDefOf.Fluid, mat, 0);
                }
            }
            /// remove entity after updating once, all flowing must complete in first update
            //this.Map.RemoveBlockEntity(global);
            MapMutationSystem.RemoveBlockEntity(this.Map, global);
        }
    }
}
