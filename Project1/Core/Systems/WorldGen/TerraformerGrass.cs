using Project1.Core.Blocks;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;

namespace Project1.Core.Systems.WorldGen;

class TerraformerGrass : Terraformer
{
    internal override void Finally(MapGenerationContext context, Chunk chunk)
    {
        int varCount = BlockDefOf.Grass.Block.Variations.Count;
        var count = Chunk.Size;
        for (int lx = 0; lx < count; lx++)
        {
            for (int ly = 0; ly < count; ly++)
            {
                //int z = chunk.HeightMap[lx][ly];
                int z = chunk.GetHeightMap(lx, ly);
                var cellId = Chunk.GetCellIndex(lx, ly, z);
                var c = chunk.GetLocalCell(lx, ly, z);
                var block = chunk.GetBlockDef(cellId);
                //if (c.Block != BlockDefOf.Soil.Block)
                if (block != BlockDefOf.Soil)
                    continue;
                var variation = (byte)context.BlockVariationRandomizer.Next(varCount);
                //c.Block = BlockDefOf.Grass.Block;
                chunk.SetBlock(cellId, BlockDefOf.Grass);
                //c.Material = MaterialDefOf.Soil;
                chunk.SetMaterial(cellId, MaterialDefOf.Soil);
                chunk.SetVariation(cellId, variation);
                //c.Variation = variation;
            }
        }
    }
}
