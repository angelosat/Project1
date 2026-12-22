using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.Simulation.Lighting;


[EnsureStaticCtorCall]
internal class LightingSystem
{
    static LightingSystem()
    {
        Registry.Register<CellsChangedEvent>(OnCellsChanged);
    }

    private static void OnCellsChanged(CellsChangedEvent e)
    {
        HashSet<(Chunk chunk, int lx, int ly)> heightMapChanges = [];
        var map = e.Map;
        foreach(var change in e.Changes)
        {
            map.TryGetAllInt(change.Position, out var chunk, out var cell);

            chunk.InvalidateLight(change.Position);

            var local = Chunk.GetLocalFromIndex(cell);
            int heightmap = chunk.GetHeightMap(local.X, local.Y);

            var prev = change.Previous;
            var next = change.Current;

            bool wasOpaque = prev.Block.Block.IsOpaque(CellData.GetBlockData(prev.Data));
            bool willBeOpaque = next.Block.Block.IsOpaque(CellData.GetBlockData(next.Data));

            if ((!wasOpaque && willBeOpaque && local.Z > heightmap) ||
                (wasOpaque && !willBeOpaque && local.Z == heightmap))
            {
                heightMapChanges.Add((chunk, local.X, local.Y));
            }
        }

        foreach (var (chunk, lx, ly) in heightMapChanges)
        {
            chunk.InvalidateHeightmap(lx, ly);
        }
    }
}
