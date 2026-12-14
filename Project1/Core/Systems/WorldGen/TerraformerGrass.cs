using System;
using Project1.Core.Simulation;
using Project1.Core.Blocks;
using Project1.Framework.Helpers;
using Project1.Core.Systems.Materials;

namespace Project1.Core.Systems.WorldGen
{
    class TerraformerGrass : Terraformer
    {
        //Random Randomizer;

        public TerraformerGrass()
        {
            //this.Finalize = (RandomThreaded random, WorldBase w, Cell c, int x, int y, int z) =>
            //{

            //};
        }

        public override Terraformer SetWorld(WorldBase w)
        {
            //this.Randomizer = new Random(w.Seed + "Grass".GetHashCode());
            return this;
        }

        protected override void Finally(MapGenerationContext context, Chunk chunk)
        {
            int varCount = BlockDefOf.Grass.Block.Variations.Count;
            var count = Chunk.Size;
            for (int lx = 0; lx < count; lx++)
            {
                for (int ly = 0; ly < count; ly++)
                {
                    int z = chunk.HeightMap[lx][ly];
                    var c = chunk.GetLocalCell(lx, ly, z);
                    if (c.Block != BlockDefOf.Soil.Block)
                        continue;
                    //var variation = (byte)this.Randomizer.Next(varCount);
                    var variation = (byte)context.BlockVariationRandomizer.Next(varCount);
                    c.Block = BlockDefOf.Grass.Block;
                    c.Material = MaterialDefOf.Soil;
                    c.Variation = variation;
                }
            }
        }
    }
}
