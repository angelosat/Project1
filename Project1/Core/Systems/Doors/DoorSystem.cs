using Microsoft.Xna.Framework;
using Project1.Core.Blocks.Doors;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Doors;

[EnsureStaticCtorCall]
internal static class DoorSystem
{
    sealed class DoorManager
    {
        readonly HashSet<BlockDoorComp> DoorComps = [];
        readonly Dictionary<IntVec3, BlockDoorComp> CellsToDoors = [];
        readonly Dictionary<BlockDoorComp, BoundingBox> BBoxLookup = [];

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
    }

    static DoorSystem()
    {
        Registry.WorldEventHooksServer.Register<MapAttachedToWorldEvent>(OnMapAttachedToWorld);

        // TODO hook to runtime events
    }

    static readonly Dictionary<MapBase, DoorManager> Managers = [];

    private static void OnMapAttachedToWorld(MapAttachedToWorldEvent e)
    {
        var manager = new DoorManager();
        Managers.Add(e.Map, manager);
        foreach(var blockEntity in e.Map.BlockEntities)
        {
            if (!blockEntity.TryGetComp<BlockDoorComp>(out var blockDoorComp))
                continue;
            manager.Register(blockDoorComp);
        }    
    }

    internal static BoundingBox GetBBox(BlockDoorComp comp)
        => Managers[comp.Map].GetBBox(comp);

    internal static BoundingBox GetBBox(MapBase map, IntVec3 cell)
        => Managers[map].GetBBox(cell);
}
