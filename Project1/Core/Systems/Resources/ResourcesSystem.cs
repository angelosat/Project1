using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Events;
using System;

#nullable enable

namespace Project1.Core.Systems.Resources;

[EnsureStaticCtorCall]
internal static class ResourcesSystem
{
    static ResourcesSystem()
    {
        Registry.WorldEventHooksServer.Register<ActorResourceDeltaEvent>(OnActorResourceDelta);

        Registry.WorldRegister<ResourceDeltaApplicationNewEvent>(OnResourceDeltaApplication);
    }

    private static void OnResourceDeltaApplication(ResourceDeltaApplicationNewEvent e)
    {
        var world = e.World;
        var entityId = e.TargetId;
        var resDef = e.Def;
        var entity = world.Resolve(entityId);
        var runtime = entity.Resources.View(e.Def);
        var oldVal = runtime.Value;
        entity.Resources.ApplyDelta(e.Def, e.Delta);
        var newVal = runtime.Value;
        if (oldVal > 0 && newVal <= 0)
        {
            world.Events.Post(new ResourceDepletedEvent(world, entityId, resDef, e.SourceId));
        }
        else if (oldVal <= 0 && newVal > 0)
        {
            world.Events.Post(new ResourceRecoveredEvent(world, entityId, resDef, e.SourceId));
        }
    }

    private static void OnActorResourceDelta(ActorResourceDeltaEvent e)
    {
    }

    internal static void RequestApplyDelta(Entity target, ResourceDef resourceDef, int delta, Entity? source)
        => target.World.Events.Post(new ResourceDeltaApplicationNewEvent((StaticWorld)target.World, target.RefId, resourceDef, delta, source?.RefId ?? EntityRefId.Null));

    internal static void RequestApplyDelta(Entity target, ResourceDef resourceDef, float delta, Entity? source)
        => RequestApplyDelta(target, resourceDef, (int)MathF.Round(delta, MidpointRounding.AwayFromZero), source);
}

internal record struct ActorResourceDeltaEvent(Actor Actor, ResourceDef Resource, int Delta) : IEventPayload;

internal record struct ResourceDepletedEvent(StaticWorld World, EntityRefId EntityId, ResourceDef Resource, EntityRefId SourceId) : IWorldEvent;
internal record struct ResourceRecoveredEvent(StaticWorld World, EntityRefId EntityId, ResourceDef Resource, EntityRefId SourceId) : IWorldEvent;
