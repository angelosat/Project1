using Project1.Core.Blocks;
using Project1.Core.Networking.Simulation;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Events;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace Project1.Core.Simulation
{
    internal interface ICellChangeRecorder
    {
        void AddEntity(BlockEntity entity);
        void Record(IntVec3 global, SetBlockArgs args);
        void RemoveEntity(BlockEntity entity);
    }

    internal class MapEdit// : ICellChangeRecorder
    {
        readonly Dictionary<BlockEntity, List<IntVec3>> CellsToAttach = [];
        readonly Dictionary<IntVec3, SetBlockArgs> Changes = [];
        readonly MapEditContext Context;
        readonly HashSet<BlockEntity> EntitiesAdded = [];
        readonly HashSet<BlockEntity> EntitiesRemoved = [];
        readonly MapBase Map;

        public MapEdit(MapBase map, MapEditContext context)
        {
            this.Map = map;
            //this.Context = context;
        }


        private void RecordAttachCellToEntity(IntVec3 global, BlockEntity entity)
        {
            if (!this.CellsToAttach.TryGetValue(entity, out var list))
                this.CellsToAttach[entity] = list = [];
            list.Add(global);
        }
        //void Remove(IntVec3 global)
        //{
        //    if (this.Map.GetBlockEntity(global) is BlockEntity entity)
        //    {
        //        this.EntitiesRemoved.Add(entity);
        //        foreach (var c in entity.CellsOccupied)
        //            this.Changes[c] = new SetBlockArgs(this.Map.ID, c, BlockDefOf.Air, MaterialDefOf.Air, 0, 0, IntVec3.Zero);

        //        // blockentity gets precedent for which cells it occupies, so we dont have to further check for simple multicelled blocks
        //        return;
        //    }
        //    this.Map.TryGetAllInt(global, out var chunk, out var index);
        //    var parts = chunk.GetParts(index, global);
        //    foreach (var p in parts)
        //        this.Changes[p] = new SetBlockArgs(this.Map.ID, p, BlockDefOf.Air, MaterialDefOf.Air, 0, 0, IntVec3.Zero);
        //}

        void Remove(IntVec3 global)
        {
            if (this.Map.GetBlockEntity(global) is BlockEntity entity)
            {
                this.Remove(entity);
                return;
            }

            this.Map.TryGetAllInt(global, out var chunk, out var index);
            var parts = chunk.GetParts(index, global);

            foreach (var p in parts)
                this.Changes[p] = new SetBlockArgs(
                    this.Map.ID,
                    p,
                    BlockDefOf.Air,
                    MaterialDefOf.Air,
                    0,
                    0,
                    IntVec3.Zero);
        }

        internal void Flush()
        {
            foreach (var (entity, cells) in this.CellsToAttach)
                foreach (var cell in cells)
                    entity.Attach(cell);
            //MapMutationSystem.ApplyChanges(this.Map, this.Changes);
            MapEditSystem.ApplyChanges(
                this.Map,
                this.Changes,
                this.EntitiesAdded,
                this.EntitiesRemoved);
            //foreach (var entity in this.EntitiesRemoved)
            //    this.Map.RemoveBlockEntityInternal(entity);
            //foreach (var entity in this.EntitiesAdded)
            //    this.Map.AddBlockEntityInternal(entity);

            // fire events
            this.Map.Events.Post(new BlocksEditedEvent(this.Map, this.Changes.Values));
            //var invalidations = this.Changes.Keys.Concat(this.EntitiesAdded.SelectMany(e => e.CellsOccupied));
            //this.Map.Events.Post(new CellsInvalidatedEvent(this.Map, invalidations));
            this.Map.Events.Post(new CellsInvalidatedEvent(this.Map, this.Changes.Keys));
            this.Map.World.Events.Post(new CellsInvalidatedWorldEvent(this.Map, this.Changes.Keys));
            foreach (var entity in this.EntitiesRemoved)
                this.Map.Events.Post(new BlockEntityRemovedEvent(entity));
            foreach (var entity in this.EntitiesAdded)
                this.Map.Events.Post(new BlockEntityAddedEvent(entity));
        }



        internal static void Modify(
            MapEditContext context,
            MapBase map,
            IEnumerable<IntVec3> targets,
            byte data)
        {
            var op = new MapEdit(map, context);
            op.Modify(targets, data);
            op.Flush();
        }

        internal void Modify(
            IEnumerable<IntVec3> targets,
            byte data)
        {
            foreach (var cell in targets)
            {

                if (!this.Changes.TryGetValue(cell, out SetBlockArgs args))
                {
                    this.Map.TryGetAllInt(cell, out var chunk, out var index);

                    args = new SetBlockArgs(
                        this.Map.ID,
                        cell,
                        chunk.GetBlockDef(index),
                        chunk.GetMaterial(index),
                        chunk.GetBlockData(index),
                        chunk.GetOrientation(index),
                        chunk.GetOriginOffset(index));
                }

                this.Changes[cell] = args with { Data = data };
            }
        }
        internal void Paint(
            IEnumerable<IntVec3> targets, BlockDef block, MaterialDef material, int orientation)
        {
            foreach (var cell in targets)
                this.Remove(cell);
            foreach (var cell in targets)
            {
                //var cellmutations = new List<(IntVec3, byte)>();
                var footprint = block.Block.GetFootprint(this.Map, cell, orientation);
                var first = footprint.First();
                var origin = first.global;
                if (block.Block.TryLinkToAdjacentBlockEntity(this.Map, cell) is BlockEntity entityExisting)
                    this.RecordAttachCellToEntity(cell, entityExisting);
                else if (block.Block.TryCreateNewBlockEntity(this.Map, cell, orientation) is BlockEntity entity)
                    this.EntitiesAdded.Add(entity);
                foreach (var (global, data) in footprint)
                    this.Changes[global] = new SetBlockArgs(this.Map.ID, global, block, material, data, orientation, origin - global);
            }
        }
        
        internal static void Paint(
            MapEditContext context, MapBase map, IEnumerable<IntVec3> targets, BlockDef block, MaterialDef material, byte data, int variation, int orientation)
        {
            //var targetcells = targets.ToArray();
            //var op = new MapEdit(map, context);
            //op.Paint(targetcells, block, material, /*data, variation, */orientation);
            //op.Flush();
            //map.Events.Post(new MapEditEvent((StaticWorld)map.World, context, MapEditType.Create, map.ID, [.. targets], block, material, data, variation, orientation));
            map.World.Events.Post(new MapEditEvent((StaticWorld)map.World, context, MapEditType.Create, map.ID, [.. targets], block, material, data, variation, orientation));
        }
        //internal void PaintWithOrigin(HashSet<IntVec3> footprint, BlockDef block, MaterialDef material, byte data, int variation, int orientation)
        //{
        //    var origin = footprint.First();
        //    foreach (var cell in footprint)
        //        this.Changes[cell] = new SetBlockArgs(this.Map.ID, cell, block, material, data, orientation, origin - cell);
        //}
        internal void PaintWithOrigin(
            HashSet<IntVec3> footprint,
            BlockDef block,
            MaterialDef material,
            byte data,
            int variation,
            int orientation)
        {
            var origin = footprint.First();

            foreach (var cell in footprint)
                this.Changes[cell] = new SetBlockArgs(
                    this.Map.ID,
                    cell,
                    block,
                    material,
                    data,
                    orientation,
                    origin - cell);
        }
        //internal static void PaintWithOrigin(MapEditContext context, MapBase map, HashSet<IntVec3> targets, BlockDef block, MaterialDef material, byte data, int variation, int orientation)
        //{
        //    var op = new MapEdit(map, context);
        //    op.PaintWithOrigin(targets, block, material, data, variation, orientation);
        //    op.Flush();
        //    map.Events.Post(new MapEditEvent((StaticWorld)map.World, context, MapEditType.Replace, map.ID, targets, block, material, data, variation, orientation));
        //}

        internal void ReplaceWithoutEntity(IntVec3 cell, BlockDef block, MaterialDef material, byte data, int variation, int orientation)
        {
            var query = new MapQuery(this.Map, cell);// this.Map.Query(cell);
            var oldFootprint = query.GetBlockFootprint();// query.Cell.Block.getfoo
            foreach (var oldCell in oldFootprint)
                this.Remove(oldCell.cell);
            var newFootprint = block.Block.GetFootprint(this.Map, cell, orientation);
            var origin = newFootprint.First().global;
            foreach (var newCell in newFootprint)
                this.Changes[newCell.global] = new SetBlockArgs(this.Map.ID, newCell.global, block, material, newCell.data, orientation, origin - newCell.global);
        }

        public static MapEdit Begin(MapBase map, MapEditContext context) => new(map, context);

        #region ICellChangeRecorder implementations
        public void Record(IntVec3 global, SetBlockArgs args)
        {
            this.Changes[global] = args;
        }
        public void AddEntity(BlockEntity entity) => this.EntitiesAdded.Add(entity);
        //public void RemoveEntity(BlockEntity entity) => this.EntitiesRemoved.Add(entity);

        internal void Remove(BlockEntity entity)
        {
            this.EntitiesRemoved.Add(entity);

            foreach (var cell in entity.CellsOccupied)
                this.Changes[cell] = new SetBlockArgs(
                    this.Map.ID,
                    cell,
                    BlockDefOf.Air,
                    MaterialDefOf.Air,
                    0,
                    0,
                    IntVec3.Zero);
        }
        #endregion

    }

    internal enum MapEditContext { Simulation, Player }
    internal enum MapEditType { Create, Replace }
}

internal record struct CellSnapshot(
    BlockDef Block,
    MaterialDef Material,
    int Data);

internal record struct CellChange(
    IntVec3 Position,
    CellSnapshot Previous,
    CellSnapshot Current);

internal record struct CellsChangedEvent(
    MapBase Map,
    IEnumerable<CellChange> Changes) : IEventPayload;
