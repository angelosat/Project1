using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.Simulation.Lighting;

public sealed class LightingEngineBucket(MapBase map)
{
    readonly MapBase Map = map;

    readonly Queue<PositionQuery>[] Buckets =
    [
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new(),
        new()
    ];

    /// <summary>
    /// Initializes skylight using a bucket-based flood fill.
    /// Seeds should be positions directly exposed to sunlight.
    /// </summary>
    public void InitializeSkylight(IEnumerable<IntVec3> seeds)
    {
        foreach (var seed in seeds)
        {
            if (!this.Map.TryQueryPosition(seed, out var pos))
                continue;

            if (pos.Cell.Opaque)
                continue;

            if (!pos.Chunk.IsAboveHeightMap(pos.Local))
                continue;

            if (pos.Chunk.GetSkylight(pos.CellIndex) >= 15)
                continue;

            pos.Chunk.SetSkylight(pos, 15);
            this.Buckets[15].Enqueue(pos);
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

                for (int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
                {
                    var global = pos.Global + IntVec3.AdjacentIntVec3[i];

                    if (!this.Map.TryQueryPosition(global, out var neighbor))
                        continue;

                    if (neighbor.Cell.Opaque)
                        continue;

                    // Cells above the heightmap receive direct sunlight.
                    int candidate = neighbor.Chunk.IsAboveHeightMap(neighbor.Local)
                        ? 15
                        : nextLevel;

                    if (candidate == 0)
                        continue;

                    byte current = neighbor.Chunk.GetSkylight(neighbor.CellIndex);

                    if (candidate <= current)
                        continue;

                    neighbor.Chunk.SetSkylight(neighbor, (byte)candidate);

                    this.Buckets[candidate].Enqueue(neighbor);
                }
            }
        }
    }
}