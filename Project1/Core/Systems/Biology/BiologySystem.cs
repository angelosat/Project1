using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Framework;
using System;

namespace Project1.Core.Systems.Biology;

[EnsureStaticCtorCall]
internal static class BiologySystem
{
    static BiologySystem()
    {
        //Registry.WorldEventHooksClient.Register<ResourceDeltaAppliedEvent>(OnResourceDeltaApplied);
        //Registry.WorldEventHooksClient.Register<ResourceDeltaEffectApplicationEvent>(OnResourceDeltaApplication);
        Registry.WorldEventHooksServer.Register<ResourceDepletedEvent>(OnResourceDepleted);
    }

    private static void OnResourceDepleted(ResourceDepletedEvent e)
    {
        if (e.Resource == ResourceDefOf.Health)
            e.World.Resolve<Actor>(e.ActorId).Kill();
    }

    private static void OnResourceDeltaApplication(ResourceDeltaEffectApplicationEvent e)
    {
        throw new NotImplementedException();
    }

    private static void OnResourceDeltaApplied(ResourceDeltaAppliedEvent e)
    {
        throw new NotImplementedException();
    }

    extension(Actor actor)
    {
        public BiologyComp Biology => actor.GetComponent<BiologyComp>();

        public bool IsIncapacitated => actor.Resources.Get(ResourceDefOf.Health).Value <= 0;
    }
}
