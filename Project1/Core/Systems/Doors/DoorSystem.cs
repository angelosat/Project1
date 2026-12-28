using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Blocks.Doors;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.Doors;

[EnsureStaticCtorCall]
internal static class DoorSystem
{
    static DoorSystem()
    {
        Registry.Register<EntityDespawnedEvent>(OnEntityDespawned);
        Registry.Register<BlockEntityAddedEvent>(OnBlockEntityAdded);
        Registry.Register<BlockEntityRemovedEvent>(OnBlockEntityRemoved);
    }

    internal static IReadOnlyCollection<BlockDoorComp> DoorsOccupiedBy(Actor actor)
        => actor.Map.Doors.DoorsOccupiedBy(actor);
    internal static void Exiting(Actor actor, BlockDoorComp doorComp)
        => actor.Map.Doors.Exiting(actor, doorComp);
    internal static BoundingBox GetBBox(BlockDoorComp comp)
        => comp.Map.Doors.GetBBox(comp);
    internal static BoundingBox GetBBox(MapBase map, IntVec3 cell)
        => map.Doors.GetBBox(cell);
    internal static IReadOnlyCollection<BlockDoorComp> GetDoorsIntersecting(Actor actor)
        => actor.Map.Doors.GetDoorsIntersecting(actor.Physics.NextAABB);
    internal static void Traversing(Actor actor, BlockDoorComp doorComp)
        => actor.Map.Doors.Traversing(actor, doorComp);

    private static void OnBlockEntityAdded(BlockEntityAddedEvent e)
    {
        if (e.Entity.TryGetComp<BlockDoorComp>(out var comp))
            e.Entity.Map.Doors.Register(comp);
    }
    private static void OnBlockEntityRemoved(BlockEntityRemovedEvent e)
    {
        if (e.Entity.TryGetComp<BlockDoorComp>(out var comp))
            e.Entity.Map.Doors.Unregister(comp);
    }
    private static void OnEntityDespawned(EntityDespawnedEvent e)
    {
        if (e.Entity is not Actor actor)
            return;
        e.Entity.Map.Doors.Exiting(actor);
    }
}

[NetworkReplicate]
internal record struct ActorLeftDoorOpenEvent(StaticWorld World, EntityRefId ActorId, IntVec3 DoorCell)
    : IWorldEvent, ISerializableNewNew<ActorLeftDoorOpenEvent>
{
    public static ActorLeftDoorOpenEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            DoorCell = r.ReadIntVec3()
        };
    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.DoorCell);
}
