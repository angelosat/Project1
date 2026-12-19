using Project1.Core.Blocks;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using System.Collections.Generic;

namespace Project1.Core.Systems.WorldGen;

class TerraformerNormal : Terraformer
{
    readonly TerraformerProperty GroundAirThresholdProp = new("Land/air threshold", 0f, -.3f, .3f, .01f, "0.00");// "##0%");

    readonly TerraformerProperty SoilDepthProp = new("Soil layer depth", .02f, 0, 1, .01f, "##0%"); // .5f;

    public override IEnumerable<TerraformerProperty> GetAdjustableParameters()
    {
        yield return GroundAirThresholdProp;// = new TerraformerProperty("Ground ratio", this.GroundRatio, 0, 1, .01f, "##0%");
        yield return SoilDepthProp;// new TerraformerProperty("Soil thickness", this.SoilThickness, 0, 1, .01f, "##0%");
    }

    public override void Initialize(MapGenerationContext context, Chunk chunk, Cell c, int x, int y, int z, double gradient)
    {
        var cellId = Chunk.GetCellIndex(x - chunk.Start.X, y - chunk.Start.Y, z);
        if (z == 0)
        {
            //c.Block = BlockDefOf.Stone.Block;
            chunk.SetBlock(cellId, BlockDefOf.Stone);
            return;
        }
        var maxZ = (float)MapBase.MaxHeight;
        float zNormal = z / maxZ - 0.5f;
        double gradientSoil = zNormal + gradient;
        var rockTurbulence = 2;//5
        double gradientRock = zNormal + gradient * rockTurbulence + this.SoilDepth;

        if (gradientRock < context.GroundAirThreshold)
        {
            //c.Block = BlockDefOf.Cobblestone.Block;
            chunk.SetBlock(cellId, BlockDefOf.Cobblestone);

            //c.Material = MaterialDefOf.Stone;
            chunk.SetMaterial(cellId, MaterialDefOf.Stone);
            return;
        }

        if (gradientSoil <= context.GroundAirThreshold)
        {
            //c.Variation = (byte)context.BlockVariationRandomizer.Next(BlockDefOf.Soil.Block.Variations.Count);
            var variation = (byte)context.BlockVariationRandomizer.Next(BlockDefOf.Soil.Block.Variations.Count);
            chunk.SetVariation(cellId, variation);
            //c.Block = BlockDefOf.Soil.Block;
            chunk.SetBlock(cellId, BlockDefOf.Soil);
            //c.Material = MaterialDefOf.Soil;
            chunk.SetMaterial(cellId, MaterialDefOf.Soil);
            return;
        }
        return;
    }
    public override void PrepareContext(MapGenerationContext context)
    {
        context.GroundAirThreshold = this.GroundAirThreshold;
    }

    public float GroundAirThreshold
    {
        get => this.GroundAirThresholdProp.Value;
        set => this.GroundAirThresholdProp.Value = value;
    }
    public float SoilDepth
    {
        get => this.SoilDepthProp.Value;
        set => this.SoilDepthProp.Value = value;
    }
}
