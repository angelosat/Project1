using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Resources;
using Project1.Framework;

namespace Project1.Core.Systems.Biology;

[EnsureStaticCtorCall]
internal static class BiologySystem
{
    static BiologySystem()
    {
        Registry.WorldEventHooksServer.Register<ResourceDepletedEvent>(OnResourceDepleted);
    }

    private static void OnResourceDepleted(ResourceDepletedEvent e)
    {
        if (e.Resource != ResourceDefOf.Health)
            return;
        var actor = e.World.Resolve<Actor>(e.EntityId);
        actor.Kill();
        e.World.Events.Post(new ActorIncapacitatedEvent(actor));
    }

    extension(Actor actor)
    {
        public BiologyComp Biology => actor.GetComponent<BiologyComp>();

        public bool IsIncapacitated => actor.Resources.Get(ResourceDefOf.Health).Value <= 0;
    }
}
