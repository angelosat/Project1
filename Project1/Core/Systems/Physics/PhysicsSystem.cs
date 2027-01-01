using Project1.Core.Entities;
using Project1.Core.Simulation;
using Project1.Core.Simulation.Physics;
using Project1.Framework;

namespace Project1.Core.Systems.Physics;

[EnsureStaticCtorCall]
internal static class PhysicsSystem
{
    static PhysicsSystem()
    {
        Registry.Register<EntityPhysicsSetEnableEvent>(OnEntityPhysicsToggled);
    }

    private static void OnEntityPhysicsToggled(EntityPhysicsSetEnableEvent e)
    {
        var entity = e.World.Resolve(e.EntityId);

        if (entity.Physics.Enabled == e.Toggle)
            return;

        entity.Physics.Enabled = e.Toggle;
        e.World.Events.Post(new EntityPhysicsEnabledChangedEvent(entity, e.Toggle));
    }

    internal static void SetEnabled(Entity entity, bool enabled)
    {
        if (entity.Physics.Enabled == enabled)
             return;
        entity.World.Events.Post(new EntityPhysicsSetEnableEvent(entity.World as StaticWorld, entity.RefId, enabled));
    }
    extension(Entity entity)
    {
        public bool AtRest => !entity.Physics.Enabled;
    }
}
