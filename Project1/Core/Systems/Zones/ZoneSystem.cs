using Project1.Core.Simulation.Physics;
using Project1.Core.Systems.Entities;
using Project1.Core.Towns.Zones;
using Project1.Framework;

namespace Project1.Core.Systems.Zones;

[EnsureStaticCtorCall]
public static class ZoneSystem
{
    static ZoneSystem()
    {
        Registry.Register<EntitySpawnedNewEvent>(OnEntitySpawned);
        Registry.Register<EntityAtRestStatusChangedEvent>(OnEntityAtRest);
    }

    private static void OnEntityAtRest(EntityAtRestStatusChangedEvent e)
    {
        var entity = e.Entity;
        var manager = entity.Map.Town.ZoneManager;
        var cell = entity.Cell.Below;
        var world = entity.World;
        if (manager.GetZoneAt(cell) is Zone zone)
        {
            if (e.AtRest)
                world.Events.Post(new EntityEnteredZoneEvent(entity, zone));
            else
                world.Events.Post(new EntityExitedZoneEvent(entity, zone));
        }
    }
    private static void OnEntitySpawned(EntitySpawnedNewEvent e)
    {
        var entity = e.Entity;
        var manager = entity.Map.Town.ZoneManager;
        if (manager.GetZoneAt(e.Entity.Cell.Below) is Zone zone)
            entity.World.Events.Post(new EntityEnteredZoneEvent(entity, zone));
    }
}
