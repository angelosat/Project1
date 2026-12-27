using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Blocks.Doors;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Doors;

sealed class DoorManagerNew(MapBase map) : MapComponent(map)
{
    readonly HashSet<BlockDoorComp> DoorComps = [];
    readonly Dictionary<IntVec3, BlockDoorComp> CellsToDoors = [];
    readonly Dictionary<BlockDoorComp, BoundingBox> BBoxLookup = [];
    readonly Dictionary<Actor, HashSet<BlockDoorComp>> IntersectionsByActor = [];
    readonly Dictionary<BlockDoorComp, HashSet<Actor>> IntersectionsByDoor = [];
    internal void Register(BlockDoorComp comp)
    {
        if (!this.DoorComps.Add(comp))
            throw new Exception();
        this.CellsToDoors.Add(comp.Parent.OriginGlobal, comp);
        this.BBoxLookup.Add(comp, comp.AABB);
    }

    internal void Unregister(BlockDoorComp comp)
    {
        if (!this.DoorComps.Remove(comp))
            throw new Exception();
        this.CellsToDoors.Remove(comp.Parent.OriginGlobal);
        this.BBoxLookup.Remove(comp);
    }

    internal BoundingBox GetBBox(BlockDoorComp comp)
        => this.BBoxLookup[comp];
    internal BoundingBox GetBBox(IntVec3 cell)
       => this.BBoxLookup[this.CellsToDoors[cell]];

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
    internal IReadOnlyCollection<BlockDoorComp> DoorsOccupiedBy(Actor actor)
    {
        if (this.IntersectionsByActor.TryGetValue(actor, out var list))
            return list;
        return [];
    }
    internal IReadOnlyCollection<Actor> GetActorsIntersecting(BlockDoorComp door)
    {
        if (this.IntersectionsByDoor.TryGetValue(door, out var list))
            return list;
        return [];
    }
}

[EnsureStaticCtorCall]
internal static class DoorSystem
{
    static DoorSystem()
    {
        //Registry.WorldEventHooksServer.Register<MapAttachedToWorldEvent>(OnMapAttachedToWorld);

        // TODO hook to runtime events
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
