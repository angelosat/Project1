using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.Simulation.Lighting;

public sealed class LightingEngineBucket(MapBase map)
{
    const int ProfileSampleMask = 255;

    long DequeuedNodes;
    long StaleNodes;
    long NeighborVisits;
    long FailedLookups;
    long OpaqueNeighbors;
    long HeightMapChecks;
    long SkylightChecks;
    long SkylightUpdates;
    long EnqueuedNodes;

    long SampledNodes;

    long NeighborIterationTicks;
    long LookupTicks;
    long OpacityTicks;
    long HeightMapTicks;
    long SkylightTicks;
    long EnqueueTicks;
    readonly MapBase Map = map;

    private readonly record struct LightNode(
        Chunk Chunk,
        int CellIndex,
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
            if (!this.Map.TryGetAll(seed, out Chunk chunk, out CellId cellIndex))
                continue;
            var index = cellIndex.Value;
            //var blockData = chunk.GetBlockData(cellIndex);
            //if (cell.Opaque)
            //if (chunk.GetBlock(cellIndex).IsOpaque(blockData))
            if (chunk.IsOpaque(index))
                    continue;

            if (!chunk.IsAboveHeightMap(seed.X & 15, seed.Y & 15, seed.Z))
                continue;

            if (chunk.GetSkylight(index) >= 15)
                continue;

            //chunk.SetSkylight(cellIndex, seed, 15);
            chunk.SetSkylightRaw(index, 15);

            this.Buckets[15].Enqueue(new LightNode(chunk, index, seed));
        }

        for (int level = 15; level > 0; level--)
        {
            var bucket = this.Buckets[level];

            while (bucket.Count > 0)
            {
                var pos = bucket.Dequeue();
                var index = pos.CellIndex;
                // Ignore stale entries.
                if (pos.Chunk.GetSkylight(index) != level)
                    continue;

                int nextLevel = level - 1;

                int baseX = pos.Global.X;
                int baseY = pos.Global.Y;
                int baseZ = pos.Global.Z;

                foreach (var offset in IntVec3.AdjacentIntVec3)
                {
                    int x = baseX + offset.X;
                    int y = baseY + offset.Y;
                    int z = baseZ + offset.Z;

                    if (!this.Map.TryGetAll(
                        x,
                        y,
                        z,
                        out var chunk,
                        out CellId cellIndex))
                        continue;
                    //foreach (var offset in IntVec3.AdjacentIntVec3)
                    //{
                    //    var global = pos.Global + offset;

                    //if (!this.Map.TryGetAll(
                    //    global,
                    //    out Chunk chunk,
                    //    out CellId cellIndex))
                    //    continue;
                    var nindex = cellIndex.Value;
                    //if (cell.Opaque)
                    if (chunk.IsOpaque(nindex))
                        continue;
                    int candidate = chunk.IsAboveHeightMap(
    x & 15,
    y & 15,
    z)
    ? 15
    : nextLevel;
                    //int candidate = chunk.IsAboveHeightMap(
                    //    global.X & 15,
                    //    global.Y & 15,
                    //    global.Z)
                    //    ? 15
                    //    : nextLevel;

                    if (candidate == 0)
                        continue;

                    byte current = chunk.GetSkylight(nindex);

                    if (candidate <= current)
                        continue;

                    chunk.SetSkylightRaw(nindex, (byte)candidate);

                    //this.Buckets[candidate].Enqueue(
                    //    new LightNode(chunk, cellIndex, global));
                    this.Buckets[candidate].Enqueue(
    new LightNode(chunk, nindex, new IntVec3(x, y, z)));
                }
            }
        }
    }
}
