using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.Entities;

[EnsureStaticCtorCall]
internal static class EntitySystem
{
    static EntitySystem()
    {
        //Registry.WorldRegister<EntityDespawnEvent>(OnEntityDespawnEvent);
        Registry.WorldRegister<EntitySpawningEvent>(OnEntitySpawn);
        Registry.WorldRegister<EntitySpawningDebugEvent>(OnEntitySpawnDebug);
        Registry.WorldRegister<EntityRegisteringEvent>(OnEntityRegister);
        Registry.WorldRegister<EntityRegisteringDebugEvent>(OnEntityRegisterDebug);
    }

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
        map.Spawn(entity, e.Position, e.Velocity);
    }
    private static void OnEntitySpawnDebug(EntitySpawningDebugEvent e)
    {
        var map = e.World.Get(e.MapId);
        var entity = e.World.Resolve(e.EntityId);
        map.Spawn(entity, e.Position, e.Velocity);
    }

    //private static void OnEntityDespawnEvent(EntityDespawnEvent e)
    //{
    //    var entity = e.World.Resolve(e.EntityId);
    //    entity.Map.DespawnInternal(entity);
    //}

    public static void Spawn(Entity entity, MapBase map, Vector3 position, Vector3 velocity)
        => entity.World.Events.Post(new EntitySpawningEvent((StaticWorld)entity.World,
                                                            entity.RefId,
                                                            map.ID,
                                                            position,
                                                            velocity));

    public static void SpawnDebug(Entity entity, MapBase map, Vector3 position, Vector3 velocity)
      => map.World.Events.Post(new EntitySpawningDebugEvent((StaticWorld)map.World,
                                                          entity.RefId,
                                                          map.ID,
                                                          position,
                                                          velocity));

    public static void Register(Entity entity, WorldBase world)//, bool immediate = false)
    //=> world.Events.Post(new EntityRegisteringEvent((StaticWorld)world, entity));
    {
        if (world is null)
            return;
        foreach (var e in entity.GetSelfAndChildren())
        {
            world.AllocateRefId(e);
            //if (immediate)
            //    world.Events.Post(new EntityRegisteringDebugEvent((StaticWorld)world, e));
            //else
                world.Events.Post(new EntityRegisteringEvent((StaticWorld)world, e));
        }
    }

    public static void RegisterDebug(Entity entity, WorldBase world)
    //=> world.Events.Post(new EntityRegisteringDebugEvent((StaticWorld)world, entity));
    {
        foreach (var e in entity.GetSelfAndChildren())
        {
            world.AllocateRefId(e);
            world.Events.Post(new EntityRegisteringDebugEvent((StaticWorld)world, e));
        }
    }
}


[NetworkReplicate]
internal record struct EntityRegisteringEvent(StaticWorld World, Entity Entity)
    : IWorldEvent, ISerializableNewNew<EntityRegisteringEvent>
{
    public static EntityRegisteringEvent Create(IDataReader r)
        => new() { Entity = GameObject.Create(r) };

    public readonly IDataWriter Write(IDataWriter w)
    {
        this.Entity.Write(w);
        return w;
    }
}

[NetworkReplicate(NetworkReplicationMode.Immediate)]
internal record struct EntityRegisteringDebugEvent(StaticWorld World, Entity Entity)
    : IWorldEvent, ISerializableNewNew<EntityRegisteringDebugEvent>
{
    public static EntityRegisteringDebugEvent Create(IDataReader r)
        => new() { Entity = GameObject.Create(r) };

    public readonly IDataWriter Write(IDataWriter w)
    {
        this.Entity.Write(w);
        return w;
    }
}

[NetworkReplicate]
internal record struct EntityDespawnNewEvent(StaticWorld World, EntityRefId EntityId)
    : IWorldEvent, ISerializableNewNew<EntityDespawnNewEvent>
{
    public static EntityDespawnNewEvent Create(IDataReader r)
        => new() { EntityId = r.ReadEntityRefId() };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId);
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
    public static EntitySpawningEvent Create(IDataReader r)
        => new() { 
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
}

[NetworkReplicate(NetworkReplicationMode.Immediate)]
internal record struct EntitySpawningDebugEvent(StaticWorld World,
                                                EntityRefId EntityId,
                                                MapId MapId,
                                                Vector3 Position,
                                                Vector3 Velocity)
    : IWorldEvent, ISerializableNewNew<EntitySpawningDebugEvent>
{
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
}

internal record struct EntitySpawnedNewEvent(StaticWorld World, EntityRefId EntityId) : IWorldEvent;