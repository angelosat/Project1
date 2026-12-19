using Project1.Core.Blocks;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.WorldGen;

class TerraformerSea : Terraformer
{
    readonly TerraformerProperty SeaLevelProp = new("Sea Level", MapBase.MaxHeight / 2 - 1, 0, MapBase.MaxHeight - 1, 1);

    protected override void LoadExtra(SaveTag save)
    {
        this.SeaLevel = save.TagValueOrDefault("Level", MapBase.MaxHeight / 2 - 1);
    }
    protected override void ReadExtra(IDataReader r)
    {
        this.SeaLevel = r.ReadInt32();
    }

    protected override void SaveExtra(SaveTag tag)
    {
        tag.Add(new SaveTag(SaveTag.Types.Int, "Level", this.SeaLevel));
    }

    protected override void WriteExtra(IDataWriter w)
    {
        w.Write(this.SeaLevel);
    }

    internal override void Finally(MapGenerationContext context, Chunk chunk)
    {
        var sandThickness = .01f;
        var landThreshold = context.GroundAirThreshold;// landTerraformer.GroundAirThreshold;
        var sandThreshold = landThreshold - sandThickness;
        for (int cellId = 0; cellId < chunk.Cells.Length; cellId++)
        {
            var cellCoords = Chunk.GetLocalFromIndex(cellId);
            var c = chunk.Cells[cellId];
            var z = cellCoords.Z;
            float zNormal = z / (float)MapBase.MaxHeight - 0.5f;
            if (z > this.SeaLevel)
                continue;
            else if (z == this.SeaLevel)
            {
                var blockdef = chunk.GetBlockDef(cellId);

                //if (c.Block == BlockDefOf.Air.Block)
                if (blockdef == BlockDefOf.Air)
                {
                    //c.Block = BlockDefOf.Fluid.Block;
                    chunk.SetBlock(cellId, BlockDefOf.Fluid);
                    //c.Material = MaterialDefOf.Water;
                    chunk.SetMaterial(cellId, MaterialDefOf.Water);
                    continue;
                }
            }
            else
            {
                var blockdef = chunk.GetBlockDef(cellId);
                //if (c.Block == BlockDefOf.Air.Block)
                if (blockdef == BlockDefOf.Air)
                {
                    //c.Block = BlockDefOf.Fluid.Block;
                    chunk.SetBlock(cellId, BlockDefOf.Fluid);
                    //c.Material = MaterialDefOf.Water;
                    chunk.SetMaterial(cellId, MaterialDefOf.Water);
                    //c.BlockData = BlockFluid.GetData(1);
                    chunk.SetBlockData(cellId, BlockFluid.GetData(1));
                    continue;
                }
            }
            if (z == 0)
                continue;
            var material = chunk.GetMaterial(cellId);
            //if (c.Material != MaterialDefOf.Soil)
            if (material != MaterialDefOf.Soil)
                continue;
            var gradients = context.GradientCache[chunk];
            var soilGradient = zNormal + gradients[cellId];
            if (sandThreshold <= soilGradient && soilGradient < landThreshold)
            {
                //c.Block = BlockDefOf.Sand.Block;
                chunk.SetBlock(cellId, BlockDefOf.Sand);
                //c.Material = MaterialDefOf.Sand;
                chunk.SetMaterial(cellId, MaterialDefOf.Sand);
            }
        }
    }

    public override IEnumerable<TerraformerProperty> GetAdjustableParameters()
    {
        yield return this.SeaLevelProp;
    }

    public int SeaLevel
    {
        get => (int)this.SeaLevelProp.Value;
        set => this.SeaLevelProp.Value = value;
    }
}
