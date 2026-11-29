using Project1.Core.Entities.Actors;
using Project1.Framework;
using Project1.Framework.Events;

namespace Project1.Core.Systems.Resources;

[EnsureStaticCtorCall]
internal static class ResourcesSystem
{
    static ResourcesSystem()
    {
        Registry.WorldEventHooksServer.Register<ActorResourceDeltaEvent>(OnActorResourceDelta);
    }

    private static void OnActorResourceDelta(ActorResourceDeltaEvent e)
    {
    }
}

internal record struct ActorResourceDeltaEvent(Actor Actor, ResourceDef Resource, int Delta) : IEventPayload;
