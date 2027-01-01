using Project1.Core.Entities;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Framework.Events;
using Project1.Framework.Serialization;

namespace Project1.Core.Simulation.Physics;

public record struct EntityPhysicsEnabledChangedEvent(Entity Entity, bool Enabled) : IEventPayload;

[NetworkReplicate]
public record struct EntityPhysicsSetEnableEvent(StaticWorld World, EntityRefId EntityId, bool Toggle) 
    : IWorldEvent, IAuthoritative, ISerializableNewNew<EntityPhysicsSetEnableEvent>
{
    public static EntityPhysicsSetEnableEvent Create(IDataReader r)
        => new()
        {
            EntityId = r.ReadEntityRefId(),
            Toggle = r.ReadBoolean()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EntityId)
            .Write(this.Toggle);
}
public record struct EntityCollisionEvent(Entity Source, Entity Target) : IEventPayload;
public record struct EntityHitGroundEvent(Entity Entity, float Force) : IEventPayload;
