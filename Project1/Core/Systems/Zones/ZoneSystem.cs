using Project1.Core.Input;
using Project1.Core.Simulation.Physics;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Physics;
using Project1.Core.Towns.Zones;
using Project1.Framework;

namespace Project1.Core.Systems.Zones;

[EnsureStaticCtorCall]
public static class ZoneSystem
{
    static ZoneSystem()
    {
        /*Hotkey = */HotkeySettings.RegisterHotkey(ToolManagement.HotkeyCategoryManagement, "Zones", ToggleGui, System.Windows.Forms.Keys.Y);


        Registry.Register<EntitySpawnedNewEvent>(OnEntitySpawned);
        Registry.Register<EntityDespawnedNewEvent>(OnEntityDepawned);
        Registry.Register<EntityAtRestStatusChangedEvent>(OnEntityAtRest);
        Registry.Register<ZoneCreatedEvent>(OnZoneCreated);
        Registry.Register<ZoneDeletedEvent>(OnZoneDeleted);
        Registry.Register<ZoneCellsChangedEvent>(OnZoneCellsChanged);
    }

    private static void OnZoneCellsChanged(ZoneCellsChangedEvent e)
    {
        foreach(var (zone, cell) in e.Removed)
        {
            var above = cell.Above;
            foreach(var entity in zone.Map.GetEntitiesAt(above))
            {
                if (!entity.AtRest)
                    continue;

                zone.Map.World.Events.Post(new EntityExitedZoneEvent(entity, zone));
            }
        }
    }

    private static void OnZoneDeleted(ZoneDeletedEvent e)
    {
        foreach (var cell in e.Zone.Cells)
        {
            foreach (var entity in e.Zone.Map.GetEntitiesAt(cell.Above))
            {
                if (!entity.AtRest)
                    continue;

                e.Zone.Map.World.Events.Post(new EntityExitedZoneEvent(entity, e.Zone));
            }
        }
    }

    private static void OnZoneCreated(ZoneCreatedEvent e)
    {
        foreach (var cell in e.Zone.Cells)
        {
            foreach (var entity in e.Zone.Map.GetEntitiesAt(cell.Above))
            {
                if (!entity.AtRest)
                    continue;

                e.Zone.Map.World.Events.Post(new EntityEnteredZoneEvent(entity, e.Zone));
            }
        }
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
    private static void OnEntityDepawned(EntityDespawnedNewEvent e)
    {
        var entity = e.Entity;
        var supportCell = entity.Cell.Below;
        var manager = entity.Map!.Town.ZoneManager;
        if (manager.GetZoneAt(supportCell) is not Zone zone)
            return;
        entity.World.Events.Post(new EntityExitedZoneEvent(entity, zone));
    }
}
