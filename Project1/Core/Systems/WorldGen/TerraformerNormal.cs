using System;
using System.Collections.Generic;
using Project1.Core.Simulation;
using Project1.Core.Blocks;
using Project1.Core.Systems.Materials;

namespace Project1.Core.Systems.WorldGen
{
    class TerraformerNormal : Terraformer
    {
        static readonly int HashMagnitude = "75745".GetHashCode();
        static readonly int HashRock = "rock".GetHashCode();
        static readonly int HashSoil = "soil".GetHashCode();
        
        //readonly Random SoilRandomizer = new(HashSoil);

        readonly TerraformerProperty GroundAirThresholdProp = new("Land/air threshold", 0f, -.3f, .3f, .01f, "0.00");// "##0%");
        readonly TerraformerProperty SoilDepthProp = new("Soil layer depth", .02f, 0, 1, .01f, "##0%"); // .5f;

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

        public double GetSoilGradient(int z, double gradient)
        {
            float zNormal = z / (float)MapBase.MaxHeight - 0.5f;
            return zNormal + gradient;
        }
        public override void PrepareContext(MapGenerationContext context)
        {
            context.GroundAirThreshold = this.GroundAirThreshold;
        }
        public override void Initialize(MapGenerationContext context, WorldBase w, Cell c, int x, int y, int z, double gradient)
        {
            //w.GroundAirThreshold = this.GroundAirThreshold;
            if (z == 0)
            {
                c.Block = BlockDefOf.Stone.Block;
                return;
            }
            var maxZ = (float)MapBase.MaxHeight;
            float zNormal = z / maxZ - 0.5f;
            double gradientSoil = zNormal + gradient;
            var rockTurbulence = 2;//5
            double gradientRock = zNormal + gradient * rockTurbulence + this.SoilDepth;

            if (gradientRock < context.GroundAirThreshold)
            {
                c.Block = BlockDefOf.Cobblestone.Block;
                c.Material = MaterialDefOf.Stone;
                return;
            }

            if (gradientSoil <= context.GroundAirThreshold)
            {
                //c.Variation = (byte)this.SoilRandomizer.Next(BlockDefOf.Soil.Block.Variations.Count);
                c.Variation = (byte)context.BlockVariationRandomizer.Next(BlockDefOf.Soil.Block.Variations.Count);
                c.Block = BlockDefOf.Soil.Block;
                c.Material = MaterialDefOf.Soil;
                return;
            }
            return;
        }

        public override IEnumerable<TerraformerProperty> GetAdjustableParameters()
        {
            yield return GroundAirThresholdProp;// = new TerraformerProperty("Ground ratio", this.GroundRatio, 0, 1, .01f, "##0%");
            yield return SoilDepthProp;// new TerraformerProperty("Soil thickness", this.SoilThickness, 0, 1, .01f, "##0%");
        }
    }
}
