using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Blocks.Doors;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Doors;

sealed class DoorManager(MapBase map) : MapComponent(map)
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
    internal void Exiting(Actor actor, BlockDoorComp doorComp)
    {
        if (!this.IntersectionsByActor.TryGetValue(actor, out var doorlist))
            throw new InvalidOperationException(
                $"Actor {actor} is not registered as intersecting door {doorComp}.");

        if (!doorlist.Contains(doorComp))
            throw new InvalidOperationException(
                $"Actor {actor} has no intersection entry for door {doorComp}.");

        if (!this.IntersectionsByDoor.TryGetValue(doorComp, out var actorlist))
            throw new InvalidOperationException(
                $"Door {doorComp} has no intersection registry.");

        if (!actorlist.Contains(actor))
            throw new InvalidOperationException(
                $"Door {doorComp} has no intersection entry for actor {actor}.");

        doorlist.Remove(doorComp);
        actorlist.Remove(actor);

        if (doorlist.Count == 0)
            this.IntersectionsByActor.Remove(actor);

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
