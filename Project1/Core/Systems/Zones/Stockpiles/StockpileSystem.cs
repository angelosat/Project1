using Project1.Core.Simulation.Physics;
using Project1.Core.Systems.Entities;
using Project1.Core.Towns.Stockpiles;
using Project1.Core.Towns.Zones;
using Project1.Framework;

namespace Project1.Core.Systems.Zones.Stockpiles;

[EnsureStaticCtorCall]
public static class StockpileSystem
{
    static StockpileSystem()
    {
        Registry.Register<EntityEnteredZoneEvent>(OnEntityEnteredZone);
        Registry.Register<EntityExitedZoneEvent>(OnEntityExitedZone);
    }

    private static void OnEntityEnteredZone(EntityEnteredZoneEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;

        if (!stockpile.Accepts(e.Entity))
            return;

        e.Entity.Map.Hauling.Register(e.Entity, stockpile);
    }
    private static void OnEntityExitedZone(EntityExitedZoneEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;

        e.Entity.Map.Hauling.Unregister(e.Entity, stockpile);
    }
}
