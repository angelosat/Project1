using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Blocks.Doors;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Doors;

sealed class DoorManagerNew(MapBase map) : MapComponent(map)
{
    readonly Dictionary<BlockDoorComp, BoundingBox> BBoxLookup = [];
    readonly Dictionary<IntVec3, BlockDoorComp> CellsToDoors = [];
    readonly HashSet<BlockDoorComp> DoorComps = [];
    readonly Dictionary<Actor, HashSet<BlockDoorComp>> IntersectionsByActor = [];
    readonly Dictionary<BlockDoorComp, HashSet<Actor>> IntersectionsByDoor = [];

    internal IReadOnlyCollection<BlockDoorComp> DoorsOccupiedBy(Actor actor)
    {
        if (this.IntersectionsByActor.TryGetValue(actor, out var list))
            return list;
        return [];
    }
    internal void Exiting(Actor parent, BlockDoorComp doorComp)
    {
        //this.ActorsTraversing.Remove(parent);
        this.IntersectionsByActor.TryGetValue(parent, out var doorlist);
        doorlist.Remove(doorComp);
        if (doorlist.Count == 0)
            this.IntersectionsByActor.Remove(parent);
        this.IntersectionsByDoor.TryGetValue(doorComp, out var actorlist);
        actorlist.Remove(parent);
        if (actorlist.Count == 0)
            this.IntersectionsByDoor.Remove(doorComp);
    }
    internal void Exiting(Actor actor)
    {
        if (!this.IntersectionsByActor.TryGetValue(actor, out var doors))
            return;
        foreach (var door in doors)
        {
            this.IntersectionsByDoor.TryGetValue(door, out var actorlist);
            actorlist.Remove(actor);
            if (actorlist.Count == 0)
                this.IntersectionsByDoor.Remove(door);
        }
        this.IntersectionsByActor.Remove(actor);
    }
    internal IReadOnlyCollection<Actor> GetActorsIntersecting(BlockDoorComp door)
    {
        if (this.IntersectionsByDoor.TryGetValue(door, out var list))
            return list;
        return [];
    }
    internal BoundingBox GetBBox(BlockDoorComp comp)
        => this.BBoxLookup[comp];
    internal BoundingBox GetBBox(IntVec3 cell)
       => this.BBoxLookup[this.CellsToDoors[cell]];
    internal IReadOnlyCollection<BlockDoorComp> GetDoorsIntersecting(BoundingBox bounds)
    {
        var min = bounds.Min.ToCell();
        var max = bounds.Max.ToCell();

        HashSet<BlockDoorComp> candidates = [];

        for (int x = min.X; x <= max.X; x++)
            for (int y = min.Y; y <= max.Y; y++)
                for (int z = min.Z; z <= max.Z; z++)
                {
                    if (this.CellsToDoors.TryGetValue(new IntVec3(x, y, z), out var door))
                        candidates.Add(door);
                }

        candidates.RemoveWhere(door => !bounds.Intersects(this.GetBBox(door)));

        return candidates;
    }
    internal void Register(BlockDoorComp comp)
    {
        if (!this.DoorComps.Add(comp))
            throw new Exception();
        //this.CellsToDoors.Add(comp.Parent.OriginGlobal, comp);
        foreach (var cell in comp.Parent.CellsOccupied)
            this.CellsToDoors.Add(cell, comp);
        this.BBoxLookup.Add(comp, comp.AABB);

    }
    internal override void Scan(BlockEntity be)
    {
        if (!be.TryGetComp<BlockDoorComp>(out var blockDoorComp))
            return;
        this.Register(blockDoorComp);
    }
    internal void Traversing(Actor parent, BlockDoorComp doorComp)
    {
        //this.ActorsTraversing.Add(parent, doorComp);
        if (!this.IntersectionsByActor.TryGetValue(parent, out var doorlist))
            this.IntersectionsByActor[parent] = doorlist = [];
        doorlist.Add(doorComp);
        if (!this.IntersectionsByDoor.TryGetValue(doorComp, out var actorlist))
            this.IntersectionsByDoor[doorComp] = actorlist = [];
        actorlist.Add(parent);
    }

    //internal void Traversing(Actor actor)
    //{
    //    var actorBounds = actor.Physics.NextAABB;
    //    var doors = this.GetDoorsIntersecting(actorBounds);
    //    foreach (var door in doors)
    //        this.Traversing(actor, door);
    //}

    internal void Unregister(BlockDoorComp comp)
    {
        if (!this.DoorComps.Remove(comp))
            throw new Exception();
        //this.CellsToDoors.Remove(comp.Parent.OriginGlobal);
        foreach (var cell in comp.Parent.CellsOccupied)
            this.CellsToDoors.Remove(cell);
        this.BBoxLookup.Remove(comp);
        if (!this.IntersectionsByDoor.TryGetValue(comp, out var actors))
            return;
        foreach (var actor in actors)
        {
            this.IntersectionsByActor.TryGetValue(actor, out var doors);
            doors.Remove(comp);
            if (doors.Count == 0)
                this.IntersectionsByActor.Remove(actor);
        }
        this.IntersectionsByDoor.Remove(comp);
    }

}
[EnsureStaticCtorCall]
internal static class DoorSystem
{
    static DoorSystem()
    {
        //Registry.WorldEventHooksServer.Register<MapAttachedToWorldEvent>(OnMapAttachedToWorld);

        // TODO hook to runtime events
        Registry.Register<EntityDespawnedEvent>(OnEntityDespawned);
        Registry.Register<EntitySpawnedNewEvent>(OnEntitySpawned);
        Registry.Register<BlockEntityAddedEvent>(OnBlockEntityAdded);
        Registry.Register<BlockEntityRemovedEvent>(OnBlockEntityRemoved);
    }

    private static void OnBlockEntityRemoved(BlockEntityRemovedEvent e)
    {
        if (e.Entity.TryGetComp<BlockDoorComp>(out var comp))
            e.Entity.Map.Doors.Register(comp);
    }

    private static void OnBlockEntityAdded(BlockEntityAddedEvent e)
    {
        if (e.Entity.TryGetComp<BlockDoorComp>(out var comp))
            e.Entity.Map.Doors.Unregister(comp);
    }

    private static void OnEntitySpawned(EntitySpawnedNewEvent e)
    {
        if (e.Entity is not Actor actor)
            return;
        //e.Entity.Map.Doors.Traversing(actor);
    }

    private static void OnEntityDespawned(EntityDespawnedEvent e)
    {
        if (e.Entity is not Actor actor)
            return;
        e.Entity.Map.Doors.Exiting(actor);
    }

    //static readonly Dictionary<MapBase, DoorManagerNew> Managers = [];
    //private static void OnMapAttachedToWorld(MapAttachedToWorldEvent e)
    //{
    //    e.Map.Comps.Add(new DoorManagerNew());
    //    //var manager = new DoorManagerNew();
    //    Managers.Add(e.Map, manager);
    //    foreach(var blockEntity in e.Map.BlockEntities)
    //    {
    //        if (!blockEntity.TryGetComp<BlockDoorComp>(out var blockDoorComp))
    //            continue;
    //        manager.Register(blockDoorComp);
    //    }    
    //}

    internal static BoundingBox GetBBox(BlockDoorComp comp)
        //=> Managers[comp.Map].GetBBox(comp);
        => comp.Map.Doors.GetBBox(comp);
    internal static BoundingBox GetBBox(MapBase map, IntVec3 cell)
        => map.Doors.GetBBox(cell);
}
