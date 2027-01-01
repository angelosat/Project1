using Project1.Core.Blocks;
using Project1.Core.Events;
using Project1.Core.Networking.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Simulation;

[EnsureStaticCtorCall]
public static class MapEditSystem
{
    static MapEditSystem()
    {
        Registry.Register<MapEditEvent>(OnMapEdit);
        Registry.Register<MapEditDebugEvent>(OnMapDebugEdit);
    }

    private static void OnMapDebugEdit(MapEditDebugEvent e)
    {
        var map = e.World.Get(e.MapId);
        if (e.Type == MapEditType.Create)
        {
            var targetcells = e.Targets;
            var op = new MapEdit(map, e.Context);
            op.Paint(targetcells, e.Block, e.Material, /*data, variation, */e.Orientation);
            op.Flush();
        }
        else if (e.Type == MapEditType.Replace)
        {
            var op = new MapEdit(map, e.Context);
            op.PaintWithOrigin(e.Targets, e.Block, e.Material, e.Data, e.Variation, e.Orientation);
            op.Flush();
        }
    }

    private static void OnMapEdit(MapEditEvent e)
    {
        var map = e.World.Get(e.MapId);
        if (e.Type == MapEditType.Create)
        {
            //MapEdit.Paint(e.Context, map, e.Targets, e.Block, e.Material, e.Data, e.Variation, e.Orientation);
            var targetcells = e.Targets;
            var op = new MapEdit(map, e.Context);
            op.Paint(targetcells, e.Block, e.Material, /*data, variation, */e.Orientation);
            op.Flush();
        }
        else if (e.Type == MapEditType.Replace)
        {
            var op = new MapEdit(map, e.Context);
            op.PaintWithOrigin(e.Targets, e.Block, e.Material, e.Data, e.Variation, e.Orientation);
            op.Flush();
        }
    }

    public static void SetBlock(
        Chunk chunk,
        int cell,
        BlockDef block)
    {
        var previousBlock = chunk.GetBlockDef(cell);
        var previousBlockData = chunk.GetBlockData(cell);

        bool blockChanged = previousBlock != block;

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

        if (blockChanged)
            chunk.SetLuminance(cell, block.Luminance);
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
        Dictionary<IntVec3, SetBlockArgs> changes,
        IEnumerable<BlockEntity> entitiesAdded,
        IEnumerable<BlockEntity> entitiesRemoved)
    {
        var pendingRemovals = entitiesRemoved.ToHashSet();
        HashSet<BlockEntity> removedEntities = [];

        HashSet<Chunk> chunksToValidate = [];
        //HashSet<(Chunk chunk, int lx, int ly)> heightMapChanges = [];
        var cellChanges = new List<CellChange>(changes.Count);
        foreach (var (global, args) in changes)
        {
            if (global.Z == 0)
                throw new Exception();

            map.TryGetAllInt(global.X, global.Y, global.Z, out var chunk, out int cell);
            chunksToValidate.Add(chunk);
            var blockDef = args.Block;

            //var prevBlock = chunk.GetBlockDef(cell);
            //var prevData = chunk.GetBlockData(cell);
            //var prevMaterial = chunk.GetMaterial(cell);
            //var prevVariation = chunk.GetVariation(cell);
            //var prevOrientation = chunk.GetOrientation(cell);
            //var prevDamage = chunk.GetDamage(cell);
            //var prevOrigin = chunk.GetOriginOffset(cell);
            //var prevState = new CellSnapshot(prevBlock, prevMaterial, prevData, prevOrientation, prevOrigin);
            var snapshot = chunk.GetCellSnapshot(cell);

            bool blockChanged = snapshot.Block != blockDef;

            if (blockChanged)
            {
                snapshot.Block.Block.OnRemoved(chunk, cell);
                //if(map.GetBlockEntity(global) is BlockEntity entity)
                //    map.RemoveBlockEntityInternal(entity);
                if (map.GetBlockEntity(global) is BlockEntity entity &&
                    pendingRemovals.Contains(entity) &&
                    removedEntities.Add(entity))
                {
                    map.RemoveBlockEntityInternal(entity);
                }
            }

            chunk.SetBlock(cell, blockDef);
            chunk.SetMaterial(cell, args.Material);
            chunk.SetBlockData(cell, args.Data);
            chunk.SetOrientation(cell, args.Orientation);
            chunk.SetOriginOffset(cell, args.Source);
            chunk.SetDamage(cell, 0);
            chunk.SetVariation(cell, 0);
          

            if (blockChanged)
            {
                blockDef.Block.OnPlaced(chunk, cell);
                chunk.SetLuminance(cell, blockDef.Luminance);
            }
            //var newData = CellData.CreateData(chunk.GetDiscovered(cell), args.Orientation, 0, chunk.GetLuminance(cell), 0, args.Data);
            //var current = new CellSnapshot(blockDef, args.Material, newData);
            var current = chunk.GetCellSnapshot(cell);

            var cellchange = new CellChange(global, snapshot, current);
            cellChanges.Add(cellchange);
            //args.Block.Block.OnPlaced(new CellQuery(map, global));

            //chunk.InvalidateCell(global);
            chunk.InvalidateCellWithoutLight(Chunk.GetLocalFromIndex(cell));

            //var local = Chunk.GetLocalFromIndex(cell);
            //bool wasOpaque = snapshot.Block.Block.IsOpaque(CellData.GetBlockData(snapshot.Data));
            //bool willBeOpaque = blockDef.Block.IsOpaque(args.Data);

            //int heightmap = chunk.GetHeightMap(local.X, local.Y);

            //if ((!wasOpaque && willBeOpaque && local.Z > heightmap) ||
            //    (wasOpaque && !willBeOpaque && local.Z == heightmap))
            //{
            //    heightMapChanges.Add((chunk, local.X, local.Y));
            //}
        }

        //foreach (var (chunk, lx, ly) in heightMapChanges)
        //{
        //    chunk.InvalidateHeightmap(lx, ly);
        //}
        map.World.Events.Post(new CellsChangedEvent(map, cellChanges));

        foreach (var chunk in chunksToValidate)
        {
            chunk.Validate();
        }
        foreach (var entity in pendingRemovals.Except(removedEntities))
            map.RemoveBlockEntityInternal(entity);

        foreach (var entity in entitiesAdded)
            map.AddBlockEntityInternal(entity);
    }

    public static BlockEntity RemoveBlockEntity(MapBase map, IntVec3 global)
    {
        if (map.GetBlockEntity(global) is not BlockEntity entity)
            return null;

        var edit = MapEdit.Begin(map, MapEditContext.Simulation);
        edit.Remove(entity);
        edit.Flush();

        return entity;
    }

    internal static void Paint(
            MapEditContext context, MapBase map, IEnumerable<IntVec3> targets, BlockDef block, MaterialDef material, byte data, int variation, int orientation)
    {
        //var targetcells = targets.ToArray();
        //var op = new MapEdit(map, context);
        //op.Paint(targetcells, block, material, /*data, variation, */orientation);
        //op.Flush();
        //map.Events.Post(new MapEditEvent((StaticWorld)map.World, context, MapEditType.Create, map.ID, [.. targets], block, material, data, variation, orientation));
        if(context == MapEditContext.Player)
            map.World.Events.Post(new MapEditDebugEvent((StaticWorld)map.World,
                                                        context,
                                                        MapEditType.Create,
                                                        map.ID,
                                                        [.. targets],
                                                        block,
                                                        material,
                                                        data,
                                                        variation,
                                                        orientation));
        else if(context == MapEditContext.Simulation)
            map.World.Events.Post(new MapEditEvent((StaticWorld)map.World,
                                                   context,
                                                   MapEditType.Create,
                                                   map.ID,
                                                   [.. targets],
                                                   block,
                                                   material,
                                                   data,
                                                   variation,
                                                   orientation));
    }

    internal static void PaintWithOrigin(
        MapEditContext context,
        MapBase map,
        HashSet<IntVec3> targets,
        BlockDef block,
        MaterialDef material,
        byte data,
        int variation,
        int orientation)
    {
        map.World.Events.Post(new MapEditEvent(
            (StaticWorld)map.World,
            context,
            MapEditType.Replace,
            map.ID,
            targets,
            block,
            material,
            data,
            variation,
            orientation));
    }
}
