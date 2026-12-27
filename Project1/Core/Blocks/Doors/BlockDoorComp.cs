using Microsoft.Xna.Framework;
using Project1.Core.Blocks.Comps;
using Project1.Core.Entities;
using Project1.Core.Simulation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Blocks.Doors;

internal sealed class BlockDoorComp : BlockComp
{
    internal new class Spec : BlockComp.Spec
    {
        public override Type CompType => typeof(BlockDoorComp);

        public override BlockComp CreateComp() => new BlockDoorComp();
    }
    public override BlockCompDef CompDef => BlockCompDefOf.Door;

    BoundingBox? _cachedAABB;
    HashSet<EntityRefId> CurrentlyOccupying = [];
    public BoundingBox AABB => _cachedAABB ??= BlockDefOf.Door.Block.GetBoundingBox(this.Parent.Map, this.Parent.OriginGlobal);
    internal override void OnSpawned(BlockEntity entity, MapBase map)
    {
        entity.Name = "Door";
    }
    internal override void Initialize()
    {
        this.Parent.Name = this.Parent.Def.LabelReadable;
    }
    internal void OnActorEntered(Entity entity) 
    {
        this.CurrentlyOccupying.Add(entity.RefId);
    }
    internal void OnActorExited(Entity entity) 
    {
        this.CurrentlyOccupying.Remove(entity.RefId);
    }
    public override void Tick()
    {
        if (this.CurrentlyOccupying.Count == 0)
            return;
        var nextEntities = new HashSet<EntityRefId>();
        foreach(var entityID in this.CurrentlyOccupying)
        {
            var entity = this.Map.World.Resolve(entityID);
            if (entity.Physics.CurrentAABB.Intersects(this.AABB))
                nextEntities.Add(entityID);
        }
        this.CurrentlyOccupying = nextEntities;
    }
    //public bool CanClose() => this.CurrentlyOccupying.Count == 0;
    //public bool CanClose() => this.Parent.CellsOccupied.All(cell=>this.Parent.Map.get);
    public bool CanClose() => this.Parent.Map.Doors.GetActorsIntersecting(this).Count == 0;

    public bool IsOpen
        => BlockDoor.GetState(this.Map, this.Parent.OriginGlobal).open;
}
