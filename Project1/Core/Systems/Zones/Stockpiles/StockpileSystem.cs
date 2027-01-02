using Project1.Core.Entities;
using Project1.Core.Towns.Stockpiles;
using Project1.Core.Towns.Zones;
using Project1.Framework;
using Project1.Framework.Events;

namespace Project1.Core.Systems.Zones.Stockpiles;

[EnsureStaticCtorCall]
public static class StockpileSystem
{
    static StockpileSystem()
    {
        Registry.Register<EntityEnteredZoneEvent>(OnEntityEnteredZone);
        Registry.Register<EntityExitedZoneEvent>(OnEntityExitedZone);
        Registry.Register<EntityStackChangedEvent>(OnEntityStackChanged);
    }
    private static void OnEntityStackChanged(EntityStackChangedEvent e)
    {
        if (!e.Entity.Map.Hauling.TrackerManager.Update(e.Entity, e.PrevValue))
            return;
        e.Entity.Map.World.Events.Post(new StockpileContentsChangedEvent(e.Entity));
    }
    private static void OnEntityEnteredZone(EntityEnteredZoneEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;

        if (!stockpile.Accepts(e.Entity))
            return;

        if(e.Entity.Map.Hauling.Register(e.Entity, stockpile))
            e.Entity.Map.World.Events.Post(new StockpileContentsChangedEvent(e.Entity));
    }
    private static void OnEntityExitedZone(EntityExitedZoneEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;

        if(e.Entity.Map.Hauling.Unregister(e.Entity, stockpile))
            e.Entity.Map.World.Events.Post(new StockpileContentsChangedEvent(e.Entity));
    }
}

internal record struct StockpileContentsChangedEvent(Entity Item) : IEventPayload;
