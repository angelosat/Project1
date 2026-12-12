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
    }

    private static void OnEntitySpawn(EntitySpawningEvent e)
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

//[NetworkReplicate(Immediate = true)]
//internal record struct EntitySpawningImmediateEvent(StaticWorld World,
//                                           EntityRefId EntityId,
//                                           MapId MapId,
//                                           Vector3 Position,
//                                           Vector3 Velocity)
//    : IWorldEvent, ISerializableNewNew<EntitySpawningEvent>
//{
//    public static EntitySpawningEvent Create(IDataReader r)
//        => new()
//        {
//            EntityId = r.ReadEntityRefId(),
//            MapId = r.ReadMapId(),
//            Position = r.ReadVector3(),
//            Velocity = r.ReadVector3(),
//        };

//    public readonly IDataWriter Write(IDataWriter w)
//        => w.Write(this.EntityId)
//            .Write(this.MapId)
//            .Write(this.Position)
//            .Write(this.Velocity);
//}

internal record struct EntitySpawnedNewEvent(StaticWorld World, EntityRefId EntityId) : IWorldEvent;