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
        var manager = e.Entity.Map.Hauling;
        if (e.Zone is Stockpile stockpile)
            if (stockpile.Accepts(e.Entity))
                manager.Register(e.Entity, stockpile);
    }
    private static void OnEntityExitedZone(EntityExitedZoneEvent e)
    {
        var manager = e.Entity.Map.Hauling;
        if (e.Zone is Stockpile stockpile)
            manager.UnRegister(e.Entity, stockpile);
    }
}
