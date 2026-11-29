using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Events;
using System;

namespace Project1.Core.Systems.Resources;

[EnsureStaticCtorCall]
internal static class ResourcesSystem
{
    static ResourcesSystem()
    {
        Registry.WorldEventHooksServer.Register<ActorResourceDeltaEvent>(OnActorResourceDelta);

        Registry.NetworkReplicate<ResourceDeltaApplicationNewEvent>(OnResourceDeltaApplication);
    }

    private static void OnResourceDeltaApplication(ResourceDeltaApplicationNewEvent e)
    {
        var world = e.World;
        var entityId = e.EntityId;
        var resDef = e.Def;
        var entity = world.Resolve(entityId);
        var runtime = entity.Resources.View(e.Def);
        var oldVal = runtime.Value;
        entity.Resources.ApplyDelta(e.Def, e.Delta);
        var newVal = runtime.Value;
        if(oldVal > 0 && newVal <= 0)
            world.Events.Post(new ResourceDepletedEvent(world, entityId, resDef));
        else if (oldVal <= 0 && newVal > 0) 
            world.Events.Post(new ResourceRecoveredEvent(world, entityId, resDef));

    }

    private static void OnActorResourceDelta(ActorResourceDeltaEvent e)
    {
    }

    internal static void RequestApplyDelta(Entity entity, ResourceDef resourceDef, int delta)
        => entity.World.Events.Post(new ResourceDeltaApplicationNewEvent((StaticWorld)entity.World, entity.RefId, resourceDef, delta));

    internal static void RequestApplyDelta(Entity entity, ResourceDef resourceDef, float delta)
        => RequestApplyDelta(entity, resourceDef, (int)MathF.Round(delta, MidpointRounding.AwayFromZero));
}

internal record struct ActorResourceDeltaEvent(Actor Actor, ResourceDef Resource, int Delta) : IEventPayload;

internal record struct ResourceDepletedEvent(StaticWorld World, EntityRefId EntityId, ResourceDef Resource) : IWorldEvent;
internal record struct ResourceRecoveredEvent(StaticWorld World, EntityRefId EntityId, ResourceDef Resource) : IWorldEvent;
