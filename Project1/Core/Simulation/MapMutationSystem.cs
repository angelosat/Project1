using Project1.Core.Blocks;
using Project1.Framework;

namespace Project1.Core.Simulation;

public static class MapMutationSystem
{
    public static void SetBlock(
        Chunk chunk,
        int cell,
        BlockDef block)
    {
        var previousBlock = chunk.GetBlockDef(cell);
        var previousBlockData = chunk.GetBlockData(cell);

        bool wasOpaque = previousBlock.Block.IsOpaque(previousBlockData);
        bool willBeOpaque = block.Block.IsOpaque(previousBlockData);

        var local = Chunk.GetLocalFromIndex(cell);
        int heightmap = chunk.GetHeightMap(local.X, local.Y);

        if ((!wasOpaque && willBeOpaque && local.Z > heightmap) ||
            (wasOpaque && !willBeOpaque && local.Z == heightmap))
        {
            chunk.MarkHeightmapDirty(local.X, local.Y);
        }

        chunk.SetBlock(cell, block);
    }

    public static void RemoveBlock(Chunk chunk, int cell)
    {
        SetBlock(chunk, cell, BlockDefOf.Air);
    }

    public static void RemoveBlock(MapBase map, IntVec3 position)
    {
        map.TryGetAllInt(position, out var chunk, out var cell);
        SetBlock(chunk, cell, BlockDefOf.Air);
    }
}
