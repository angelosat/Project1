using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.Entities;

[EnsureStaticCtorCall]
internal static class EntitySystem
{
    static EntitySystem()
    {
        Registry.WorldRegister<EntitySpawningEvent>(OnEntitySpawn);
        Registry.WorldRegister<EntitySpawningDebugEvent>(OnEntitySpawnDebug);
        Registry.WorldRegister<EntityDespawningEvent>(OnEntityDespawn);
        Registry.WorldRegister<EntityDespawningDebugEvent>(OnEntityDespawnDebug);
        Registry.WorldRegister<EntityRegisteringEvent>(OnEntityRegister);
        Registry.WorldRegister<EntityRegisteringDebugEvent>(OnEntityRegisterDebug);
        Registry.WorldRegister<EntityDisposingEvent>(OnEntityDispose);
        Registry.WorldRegister<EntityStackUpdatingEvent>(OnEntityStackUpdating);
    }

    private static void OnEntityDespawn(EntityDespawningEvent e)
    {
        var entity = e.World.Resolve(e.EntityId);
        var map = entity.Map;
        if (map is null)
            return;
        entity.OnDespawn(map);
        $"[{map.Net}] despawned {entity}".ToConsole();
        if (!map.Remove(entity, e.LastCell))
            throw new Exception();

        // post before setting map to null so handlers can retrieve it and perform cleanup
        e.World.Events.Post(new EntityDespawnedNewEvent(entity)); 

        entity.Map = null;
    }

    private static void OnEntityDespawnDebug(EntityDespawningDebugEvent e)
    {
        var entity = e.World.Resolve(e.EntityId);
        var map = entity.Map;
        if (map is null)
            return;
        entity.OnDespawn(map);
        if (!map.Remove(entity, e.LastCell))
            throw new Exception();
        e.World.Events.Post(new EntityDespawnedNewEvent(entity));

        entity.Map = null;
    }

    private static void OnEntityDispose(EntityDisposingEvent e)
        => e.World.DisposeEntity(e.EntityId);

    private static void OnEntityRegister(EntityRegisteringEvent e)
    {
        e.World.RegisterInt(e.Entity);
        e.World.Events.Post(new EntityRegisteredNewEvent(e.World, e.Entity.RefId));
    }

    private static void OnEntityRegisterDebug(EntityRegisteringDebugEvent e)
    {
        e.World.RegisterInt(e.Entity);
        e.World.Events.Post(new EntityRegisteredNewEvent(e.World, e.Entity.RefId));
    }

    private static void OnEntitySpawn(EntitySpawningEvent e)
    {
        var map = e.World.Get(e.MapId);
        var entity = e.World.Resolve(e.EntityId);
        Detach(entity);
        map.Spawn(entity, e.Position, e.Velocity);
    }

    private static void OnEntitySpawnDebug(EntitySpawningDebugEvent e)
    {
        var map = e.World.Get(e.MapId);
        var entity = e.World.Resolve(e.EntityId);
        Detach(entity);
        map.Spawn(entity, e.Position, e.Velocity);
    }

    private static void OnEntityStackUpdating(EntityStackUpdatingEvent e)
    {
        var entity = e.World.Resolve(e.EntityId);
        entity.SetStackSize(e.Size);
        if (e.World.Net.IsClient)
            return;
        if (entity.IsEmpty)
            Dispose(entity);
    }

    internal static void Despawn(Entity entity)
    {
        if (entity.Net.IsClient)
            return;
        entity.World.Events.Post(new EntityDespawningEvent((StaticWorld)entity.World, entity.RefId, entity.Cell));
    }

    internal static void DespawnDebug(Entity entity)
        => entity.World.Events.Post(new EntityDespawningDebugEvent((StaticWorld)entity.World, entity.RefId, entity.Cell));

    internal static void Detach(Entity entity)
    {
        entity.ContainerNew?.Remove(entity);
        entity.ContainerNew = null;
        entity.Container?.RemoveInternal(entity);
        entity.Container = null;
        entity.Slot?.Assign(EntityRefId.Null);
        //if (entity.Slot is not null)
        //    InventorySystem.SlotAssign(entity.Slot, null);

        //entity.Slot = null;
        entity.Transform.Anchor = null;
        if (entity.Map is not null)
            Despawn(entity);
        entity.Parent = null;
    }

    public static void ApplyStackDelta(Entity item, int delta)
    {
        var e = new EntityStackUpdatingEvent((StaticWorld)item.World, item.RefId, item.StackSize + delta);
        if (item.World is not null)
            item.World.Events.Post(e);
        else
            item.SetStackSize(e.Size);
    }

    public static void Dispose(Entity entity)
        => entity.World.Events.Post(new EntityDisposingEvent((StaticWorld)entity.World, entity.RefId));

    public static void Register(Entity entity, WorldBase world)
    {
        if (world is null)
            return;
        foreach (var ent in entity.GetSelfAndChildren())
        {
            world.AllocateRefId(ent);
            var e = new EntityRegisteringEvent((StaticWorld)world, ent);
            if (world.Net is not null)
                world.Events.Post(e);
            else
                OnEntityRegister(e);
        }
    }

    public static void RegisterDebug(Entity entity, WorldBase world)
    {
        foreach (var e in entity.GetSelfAndChildren())
        {
            world.AllocateRefId(e);
            world.Events.Post(new EntityRegisteringDebugEvent((StaticWorld)world, e));
        }
    }

    public static void Spawn(Entity entity, MapBase map, Vector3 position, Vector3 velocity)
    {
        var e = new EntitySpawningEvent((StaticWorld)map.World,
                                        entity.RefId,
                                        map.ID,
                                        position,
                                        velocity);
        if (entity.World.Net is not null)
            entity.World.Events.Post(e);
        else
            OnEntitySpawn(e);
    }

    public static void SpawnDebug(Entity entity, MapBase map, Vector3 position, Vector3 velocity)
        => map.World.Events.Post(new EntitySpawningDebugEvent((StaticWorld)map.World,
                                                              entity.RefId,
                                                              map.ID,
                                                              position,
                                                              velocity));

    public static void TransferStack(Entity source, Entity destination, int amount)
    {
        var finalAmount = destination.GetAbsorbableAmount(source, amount);
        if (finalAmount == 0)
            throw new InvalidOperationException();
        ApplyStackDelta(source, -finalAmount);
        ApplyStackDelta(destination, finalAmount);
    }
}

[NetworkReplicate]
internal record struct EntityStackUpdatingEvent(StaticWorld World, EntityRefId EntityId, int Size)
    : IWorldEvent, ISerializableNewNew<EntityStackUpdatingEvent>
{
    #region ISerializableNewNew implementations
    public static EntityStackUpdatingEvent Create(IDataReader r)
        => new()
        {
            EntityId = r.ReadEntityRefId(),
            Size = r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId)
            .Write(this.Size);
    #endregion
}

[NetworkReplicate]
internal record struct EntityDisposingEvent(StaticWorld World, EntityRefId EntityId)
    : IWorldEvent, ISerializableNewNew<EntityDisposingEvent>
{
    #region ISerializableNewNew implementations
    public static EntityDisposingEvent Create(IDataReader r)
     => new() { EntityId = r.ReadEntityRefId() };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId);
    #endregion
}

[NetworkReplicate]
internal record struct EntityRegisteringEvent(StaticWorld World, Entity Entity)
    : IWorldEvent, ISerializableNewNew<EntityRegisteringEvent>
{
    #region ISerializableNewNew implementations
    public static EntityRegisteringEvent Create(IDataReader r)
        => new() { Entity = GameObject.Create(r) };

    public readonly IDataWriter Write(IDataWriter w)
    {
        this.Entity.Write(w);
        return w;
    }
    #endregion
}

[NetworkReplicate(NetworkReplicationMode.Immediate)]
internal record struct EntityRegisteringDebugEvent(StaticWorld World, Entity Entity)
    : IWorldEvent, ISerializableNewNew<EntityRegisteringDebugEvent>
{
    #region ISerializableNewNew implementations
    public static EntityRegisteringDebugEvent Create(IDataReader r)
        => new() { Entity = GameObject.Create(r) };

    public readonly IDataWriter Write(IDataWriter w)
    {
        this.Entity.Write(w);
        return w;
    }
    #endregion
}

[NetworkReplicate]
internal record struct EntityDespawningEvent(StaticWorld World, EntityRefId EntityId, IntVec3 LastCell)
    : IWorldEvent, ISerializableNewNew<EntityDespawningEvent>
{
    #region ISerializableNewNew implementations
    public static EntityDespawningEvent Create(IDataReader r)
        => new()
        {
            EntityId = r.ReadEntityRefId(),
            LastCell = r.ReadIntVec3()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId)
            .Write(this.LastCell);
    #endregion
}

[NetworkReplicate(NetworkReplicationMode.Immediate)]
internal record struct EntityDespawningDebugEvent(StaticWorld World, EntityRefId EntityId, IntVec3 LastCell)
    : IWorldEvent, ISerializableNewNew<EntityDespawningDebugEvent>
{
    #region ISerializableNewNew implementations
    public static EntityDespawningDebugEvent Create(IDataReader r)
         => new()
         {
             EntityId = r.ReadEntityRefId(),
             LastCell = r.ReadIntVec3()
         };
    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId)
            .Write(this.LastCell);
    #endregion
}

internal record struct EntityRegisteredNewEvent(StaticWorld World, EntityRefId EntityId) : IWorldEvent;

[NetworkReplicate]
internal record struct EntitySpawningEvent(StaticWorld World,
                                           EntityRefId EntityId,
                                           MapId MapId,
                                           Vector3 Position,
                                           Vector3 Velocity)
    : IWorldEvent, ISerializableNewNew<EntitySpawningEvent>
{
    #region ISerializableNewNew implementations
    public static EntitySpawningEvent Create(IDataReader r)
        => new()
        {
            EntityId = r.ReadEntityRefId(),
            MapId = r.ReadMapId(),
            Position = r.ReadVector3(),
            Velocity = r.ReadVector3(),
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId)
            .Write(this.MapId)
            .Write(this.Position)
            .Write(this.Velocity);
    #endregion
}

[NetworkReplicate(NetworkReplicationMode.Immediate)]
internal record struct EntitySpawningDebugEvent(StaticWorld World,
                                                EntityRefId EntityId,
                                                MapId MapId,
                                                Vector3 Position,
                                                Vector3 Velocity)
    : IWorldEvent, ISerializableNewNew<EntitySpawningDebugEvent>
{
    #region ISerializableNewNew implementations
    public static EntitySpawningDebugEvent Create(IDataReader r)
        => new()
        {
            EntityId = r.ReadEntityRefId(),
            MapId = r.ReadMapId(),
            Position = r.ReadVector3(),
            Velocity = r.ReadVector3(),
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId)
            .Write(this.MapId)
            .Write(this.Position)
            .Write(this.Velocity);
    #endregion
}

internal record struct EntitySpawnedNewEvent(StaticWorld World, Entity Entity) : IWorldEvent;
internal record struct EntityDespawnedNewEvent(Entity Entity) : IEventPayload;