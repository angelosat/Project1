using Project1.Core.Entities;
using Project1.Core.Simulation;
using Project1.Framework;
using System;

namespace Project1.Core.Systems.Resources;

[EnsureStaticCtorCall]
internal static class ResourcesSystem
{
    static ResourcesSystem()
    {
        Registry.RegisterActorTab("Resources", typeof(ResourcesGui));
        //Registry.WorldEventHooksServer.Register<ActorResourceDeltaEvent>(OnActorResourceDelta);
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

    //private static void OnActorResourceDelta(ActorResourceDeltaEvent e)
    //{
    //}

    //internal static void RequestApplyDelta(Entity target, ResourceDef resourceDef, int delta, Entity? source)
    //    => target.World.Events.Post(new ResourceDeltaApplicationNewEvent((StaticWorld)target.World, target.RefId, resourceDef, delta, source?.RefId ?? EntityRefId.Null));

    internal static void RequestApplyDelta(Entity target, ResourceDef resourceDef, float delta, Entity? source)
        => target.World.Events.Post(new ResourceDeltaApplicationNewEvent((StaticWorld)target.World, target.RefId, resourceDef, delta, source?.RefId ?? EntityRefId.Null));
        //=> RequestApplyDelta(target, resourceDef, (int)MathF.Round(delta, MidpointRounding.AwayFromZero), source);
}
