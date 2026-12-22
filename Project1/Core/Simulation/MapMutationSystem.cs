using Project1.Core.Blocks;
using Project1.Core.Helpers;
using Project1.Core.Networking.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;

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

    public static void ApplyChanges(
        MapBase map,
        Dictionary<IntVec3, SetBlockArgs> changes)
    {
        HashSet<Chunk> chunksToValidate = [];
        HashSet<(Chunk chunk, int lx, int ly)> heightMapChanges = [];
        foreach (var (global, args) in changes)
        {
            if (global.Z == 0)
                throw new Exception();

            map.TryGetAllInt(global.X, global.Y, global.Z, out var chunk, out int cell);
            chunksToValidate.Add(chunk);
            var blockDef = args.Block.BlockDef;

            var previousBlock = chunk.GetBlockDef(cell);
            var previousData = chunk.GetBlockData(cell);

            chunk.SetBlock(cell, blockDef);
            chunk.SetMaterial(cell, args.Material);
            chunk.SetBlockData(cell, args.Data);
            chunk.SetOrientation(cell, args.Orientation);
            chunk.SetOrigin(cell, args.Source);
            chunk.SetDamage(cell, 0);
            chunk.SetVariation(cell, 0);

            args.Block.OnPlaced(new CellQuery(map, global));

            chunk.InvalidateCell(global);
            var local = Chunk.GetLocalFromIndex(cell);
            bool wasOpaque = previousBlock.Block.IsOpaque(previousData);
            bool willBeOpaque = blockDef.Block.IsOpaque(args.Data);

            int heightmap = chunk.GetHeightMap(local.X, local.Y);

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
        foreach (var chunk in chunksToValidate)
        {
            chunk.Validate();
        }
    }
}
