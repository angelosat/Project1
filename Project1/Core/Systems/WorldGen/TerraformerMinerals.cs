using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Core.Blocks;
using Project1.Core.Systems.Materials;

namespace Project1.Core.Systems.WorldGen
{
    class TerraformerMinerals : Terraformer
    {
        class Template
        {
            public string Name;
            public int Frequency;
            public MaterialDef Material;
            public int MaxVeinSize;
            public int MinZ, MaxZ;

            public Template(string name, MaterialDef material, int frequency, int maxVeinSize, int minZ, int maxZ)
            {
                this.Name = name;
                this.Frequency = frequency;
                this.Material = material;
                this.MaxVeinSize = maxVeinSize;
                this.MinZ = minZ;
                this.MaxZ = maxZ;
            }

            
        }

        static readonly Template Coal = new("Coal", MaterialDefOf.Coal, 64, 40, 1, 128);
        static readonly Template Iron = new("Iron", MaterialDefOf.Iron, 32, 30, 1, 96);
        static readonly Template Gold = new("Gold", MaterialDefOf.Gold, 16, 20, 1, 64);
        static readonly Dictionary<string, Template> Dictionary = new Dictionary<string, Template>(){
            {Coal.Name, Coal},
            {Iron.Name, Iron},
            {Gold.Name, Gold}
        };
     
     
        public override void Generate(MapGenerationContext context, MapBase map)
        {
            var mapSize = map.GetSizeInChunks() * Chunk.Size;
            //foreach (var ore in this.Templates)
            foreach (var ore in Dictionary.Values)
            {
                var seed = ore.Name.GetHashCode() + map.World.Seed;
                Random r = new Random(seed);
                var maxVeins = ore.Frequency * map.ActiveChunks.Count;
                for (int i = 0; i < maxVeins; i++)
                {
                    int x = r.Next(mapSize);
                    int y = r.Next(mapSize);
                    int z = r.Next(ore.MaxZ);
                    var next = new IntVec3(x, y, z);
                    var cellId = Chunk.GetCellIndexInt(next);
                    var chunk = map.GetChunk(next);
                    //var c = map.GetCell(next);
                    
                    //if (c.Block != BlockDefOf.Cobblestone.Block)
                    if (chunk.GetBlockDef(cellId) != BlockDefOf.Cobblestone)
                        continue;
                    //c.Block = BlockDefOf.Mineral.Block;
                    chunk.SetBlock(cellId, BlockDefOf.Mineral);
                    //c.Material = ore.Material;
                    chunk.SetMaterial(cellId, ore.Material);
                    for (int j = 0; j < ore.MaxVeinSize; j++)
                    {
                        //next += VectorHelper.Adjacent[r.Next(6)]; //slow?
                        next += IntVec3.AdjacentIntVec3[r.Next(6)]; //slow?

                        if (!map.IsInBounds(next))
                            continue;
                        //c = map.GetCell(next);
                        var nextId = Chunk.GetCellIndexInt(next);
                        var nchunk = map.GetChunk(next);
                        //if (c.Block != BlockDefOf.Cobblestone.Block)
                        if (nchunk.GetBlockDef(nextId) != BlockDefOf.Cobblestone)
                            continue;

                        //c.Block = BlockDefOf.Mineral.Block;
                        nchunk.SetBlock(nextId, BlockDefOf.Mineral);
                        //c.Material = ore.Material;
                        nchunk.SetMaterial(nextId, ore.Material);
                    }
                }
            }
        }

    }
}
