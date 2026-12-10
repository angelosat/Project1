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
    }

    private static void OnEntityDespawnEvent(EntityDespawnEvent e)
    {
        var entity = e.World.Resolve(e.EntityId);
        entity.Map.DespawnInternal(entity);
    }
}

[NetworkReplicate]
internal record struct EntityDespawnEvent(StaticWorld World, EntityRefId EntityId)
    : IWorldEvent, ISerializableNewNew<EntityDespawnEvent>
{
    public static EntityDespawnEvent Create(IDataReader r)
        => new() { EntityId = r.ReadEntityRefId() };

    public IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId);
}
