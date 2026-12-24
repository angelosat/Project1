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
        var entity = e.World.Resolve(e.EntityId);
        if (entity.GetComponent<BiologyComp>() is not BiologyComp comp)
            return;
        comp.TimeIncapacitated = entity.World.CurrentTick;
        entity.Kill();
        if (entity is Actor actor)
            e.World.Events.Post(new ActorIncapacitatedEvent(actor));
    }

    extension(Actor actor)
    {
        public BiologyComp Biology => actor.GetComponent<BiologyComp>();

        public bool IsIncapacitated => actor.Resources.Get(ResourceDefOf.Health).Value <= 0;
    }
}
