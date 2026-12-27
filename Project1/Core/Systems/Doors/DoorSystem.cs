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
[EnsureStaticCtorCall]
internal static class DoorSystem
{
    static DoorSystem()
    {
        Registry.Register<EntityDespawnedEvent>(OnEntityDespawned);
        Registry.Register<EntitySpawnedNewEvent>(OnEntitySpawned);
        Registry.Register<BlockEntityAddedEvent>(OnBlockEntityAdded);
        Registry.Register<BlockEntityRemovedEvent>(OnBlockEntityRemoved);
    }

    private static void OnBlockEntityRemoved(BlockEntityRemovedEvent e)
    {
        if (e.Entity.TryGetComp<BlockDoorComp>(out var comp))
            e.Entity.Map.Doors.Unregister(comp);
    }

    private static void OnBlockEntityAdded(BlockEntityAddedEvent e)
    {
        if (e.Entity.TryGetComp<BlockDoorComp>(out var comp))
            e.Entity.Map.Doors.Register(comp);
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
