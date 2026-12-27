using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Blocks;
using Project1.Core.Blocks.Doors;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Interactions;
using Project1.Core.Systems.Doors;
using Project1.Core.Systems.Interactions;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.AI.Behaviors.Pathing;

sealed class BehaviorResolveDoors : Behavior
{
    readonly Dictionary<IntVec3, BlockDoorComp> CellsToComps = [];
    readonly HashSet<IntVec3> OpenedDoors = [];

    public override object Clone()
    {
        throw new NotImplementedException();
    }
    public override BehaviorState Tick(Actor parent, AIState state)
    {
        var actorBox = parent.Physics.NextAABB;
        //var map = parent.Map;
        //if (parent.Cell != parent.LastCell && map.GetBlockDef(parent.LastCell) == BlockDefOf.Door)
        //{
        //    var door = parent.LastCell;
        //    var comp = map.GetBlockEntity(door).GetComp<BlockDoorComp>();
        //    this.OpenedDoors.Remove(door);
        //    this.CellsToComps.Remove(door);
        //    comp.OnActorExited(parent);
        //    if (comp.CanClose())
        //        InteractionSystem.Perform(parent, InteractionDefOf.ToggleDoor, new InteractionTarget(parent.Map, door));
        //}
        foreach (var door in this.OpenedDoors.ToArray())
        {
            //var doorBox = this.CellsToComps[door].AABB;
            var doorBox = DoorSystem.GetBBox(parent.Map, door);
            if (!actorBox.Intersects(doorBox))
            {
                this.OpenedDoors.Remove(door);
                var comp = this.CellsToComps[door];
                comp.OnActorExited(parent);
                this.CellsToComps.Remove(door);
                if (comp.CanClose())
                    InteractionSystem.Perform(parent, InteractionDefOf.ToggleDoor, new InteractionTarget(parent.Map, door));
            }
        }
        return HandleByCorners(parent);
    }

    protected override void AddSaveData(SaveTag tag)
    {
        this.OpenedDoors.Save(tag, "OpenedDoors");
    }

    internal override void Load(SaveTag tag)
    {
        this.OpenedDoors.Load(tag, "OpenedDoors");
    }

    private BehaviorState HandleByCorners(Actor parent)
    {
        // THE CHECKS TO OPEN OR CLOSE DOOR MUST BE THE SAME
        var corners = parent.Physics.NextAABB.GetCorners();
        var map = parent.Map;
        var occupiedCells = corners.Select(c => c.ToCell()).Distinct();
        foreach (var cellVec in occupiedCells)
        {
            //var index = cellVec.ToCellIndex();
            if (!map.TryGetAllInt(cellVec.X, cellVec.Y, cellVec.Z, out var chunk, out var index))
                continue;
            //var cell = map.GetCell(cellVec);
            //if (cell is null)
            //    continue;
            var door = chunk.GetOrigin(index, cellVec);
            //var door = Cell.GetOrigin(map, cellVec);
            //var cellOrigin = map.GetCell(door);
            //if (cellOrigin == null) // why check this? is actor at the edge of map? departing?
            //    continue;
            if (!map.TryGetAllInt(door.X, door.Y, door.Z, out var dChunk, out var dIndex))
                continue;
            var block = dChunk.GetBlockDef(dIndex);
            if (block != BlockDefOf.Door)
                continue;
            // TODO if the door was for any reason closed by someone else while the actor is in the cell it occypies,
            // the actor will get stuck and he won't attempt to reopen the door because it is still in openeddoors
            // and will get skipped
            if (this.OpenedDoors.Contains(door)) 
                continue;
            var blockData = dChunk.GetBlockData(dIndex);
            var (open, locked) = BlockDoor.GetState(blockData);
            var doorComp = map.GetBlockComp<BlockDoorComp>(cellVec);
            this.OpenedDoors.Add(door);
            this.CellsToComps.Add(door, doorComp);
            doorComp.OnActorEntered(parent);
            if (!open)
                InteractionSystem.Perform(parent, InteractionDefOf.ToggleDoor, new InteractionTarget(parent.Map, door));

            return BehaviorState.Fail;
        }
        return BehaviorState.Fail;
    }
}
