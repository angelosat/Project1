using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.Simulation.Lighting;

public sealed class LightingEngineBucket(MapBase map)
{
    readonly MapBase Map = map;

    private readonly record struct LightNode(
        Chunk Chunk,
        CellId CellIndex,
        IntVec3 Global);

        readonly Queue<LightNode>[] Buckets =
    [
        new(), new(), new(), new(),
        new(), new(), new(), new(),
        new(), new(), new(), new(),
        new(), new(), new(), new()
    ];

    public void InitializeSkylight(IEnumerable<IntVec3> seeds)
    {
        foreach (var seed in seeds)
        {
            if (!this.Map.TryGetAll(seed, out var chunk, out var cell, out CellId cellIndex))
                continue;

            //var blockData = chunk.GetBlockData(cellIndex);
            //if (cell.Opaque)
            //if (chunk.GetBlock(cellIndex).IsOpaque(blockData))
            if (chunk.IsOpaque(cellIndex))
                    continue;

            if (!chunk.IsAboveHeightMap(seed.X & 15, seed.Y & 15, seed.Z))
                continue;

            if (chunk.GetSkylight(cellIndex) >= 15)
                continue;

            //chunk.SetSkylight(cellIndex, seed, 15);
            chunk.SetSkylightRaw(cellIndex, 15);

            this.Buckets[15].Enqueue(new LightNode(chunk, cellIndex, seed));
        }

        for (int level = 15; level > 0; level--)
        {
            var bucket = this.Buckets[level];

            while (bucket.Count > 0)
            {
                var pos = bucket.Dequeue();

                // Ignore stale entries.
                if (pos.Chunk.GetSkylight(pos.CellIndex) != level)
                    continue;

                int nextLevel = level - 1;


                foreach (var offset in IntVec3.AdjacentIntVec3)
                {
                    var global = pos.Global + offset;
                   
                    if (!this.Map.TryGetAll(
                        global,
                        out var chunk,
                        out var cell,
                        out CellId cellIndex))
                        continue;

                    
                    //if (cell.Opaque)
                    if(chunk.IsOpaque(cellIndex))
                        continue;

                    int candidate = chunk.IsAboveHeightMap(
                        global.X & 15,
                        global.Y & 15,
                        global.Z)
                        ? 15
                        : nextLevel;

                    if (candidate == 0)
                        continue;

                    byte current = chunk.GetSkylight(cellIndex);

                    if (candidate <= current)
                        continue;

                    chunk.SetSkylightRaw(cellIndex, (byte)candidate);

                    this.Buckets[candidate].Enqueue(
                        new LightNode(chunk, cellIndex, global));
                }
            }
        }
    }
}
