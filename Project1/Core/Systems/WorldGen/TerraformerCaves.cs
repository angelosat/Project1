using System;
using System.Diagnostics;
using Project1.Core.Blocks;
using Project1.Core.Simulation;

namespace Project1.Core.Systems.WorldGen
{
    /// <summary>
    /// TODO: add a height factor to create bigger caves towards bottom of map
    /// </summary>
    class TerraformerCaves : Terraformer
    {
        static readonly int Hash1 = "ridged1".GetHashCode();
        static readonly int Hash2 = "ridged2".GetHashCode();

        byte[] RidgedSeed;
        byte[] RidgedSeed2;
        int CaveFrequency = 16;//64
        float Threshold = 0.1f;//0.05f
        
        static public Stopwatch Watch = new();

        public override void Initialize(MapGenerationContext context, Chunk chunk, Cell c, int x, int y, int z, double g)
        {
            Watch.Start();
            if (z == 0)
                return;
            if (c.Block == BlockDefOf.Air.Block ||
                c.Block == BlockDefOf.Fluid.Block ||
                c.Block == BlockDefOf.Sand.Block)
                return;

            //double ridged = Generator.Perlin3D(x, y, z, this.CaveFrequency, this.RidgedSeed);
            //double ridged2 = Generator.Perlin3D(x, y, z, this.CaveFrequency, this.RidgedSeed2);

            //if (ridged > -this.Threshold && ridged < this.Threshold && ridged2 > -this.Threshold && ridged2 < this.Threshold)
            //    if (z > 0)
            //        c.Block = BlockDefOf.Air.Block;
            double ridged = Generator.Perlin3D(x, y, z, this.CaveFrequency, this.RidgedSeed);

            if (ridged <= -this.Threshold || ridged >= this.Threshold)
                return;

            double ridged2 = Generator.Perlin3D(x, y, z, this.CaveFrequency, this.RidgedSeed2);

            if (ridged2 > -this.Threshold && ridged2 < this.Threshold)
                c.Block = BlockDefOf.Air.Block;
            Watch.Stop();
        }

        private static void CavesVariation(Cell c, int z, double ridged)
        {
            float sealevel = MapBase.MaxHeight / 2f;
            float distanceFromSeaLevel = (sealevel - z) / sealevel;
            if (ridged * distanceFromSeaLevel < -.2f)
                c.Block = BlockDefOf.Air.Block;
        }
        public override Terraformer SetWorld(WorldBase w)
        {
            this.RidgedSeed = BitConverter.GetBytes(w.Seed + Hash1);
            this.RidgedSeed2 = BitConverter.GetBytes(w.Seed + Hash2);
            return this;
        }
    }
}
