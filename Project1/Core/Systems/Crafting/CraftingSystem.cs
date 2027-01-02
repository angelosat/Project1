using Project1.Core.Entities;
using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Zones.Stockpiles;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.Crafting;

[EnsureStaticCtorCall]
internal static class CraftingSystem
{
    static CraftingSystem()
    {
        Registry.Register<CraftingOrderUpdatingEvent>(OnCraftingOrderChanging);
        Registry.Register<StockpileContentsChangedEvent>(OnStockpileContentsChanged);
    }

    private static void OnStockpileContentsChanged(StockpileContentsChangedEvent e)
    {
        var item = e.Item;
        var manager = item.Map.Town.Crafting;
        var affectedOrders = manager.GetOrdersByProduct(item.Def);
        foreach (var order in affectedOrders)
            if (order.Mode == CraftMode.StockpileLimit)
                order.MarkDirty();
    }

    private static void OnCraftingOrderChanging(CraftingOrderUpdatingEvent e)
    {
        var map = e.World.Get(e.MapId);
        var manager = map.Town.Crafting;
        var order = manager.Get(e.OrderId);
        order.TargetAmount += e.AmountDelta;
        if (e.PriorityDelta > 0)
            order.Workstation.MoveDown(order);
        else if (e.PriorityDelta < 0)
            order.Workstation.MoveDown(order);
        order.Mode = e.Mode;
        map.Events.Post(new CraftOrderUpdatedEvent(order));
    }

    public static bool IsFuel(Entity i)
        => GetFuelValue(i) > 0;

    public static int GetFuelValue(Entity i) 
        => (i.Def == ItemDefOf.Ingredient && i.Profile is MaterialRefinementDef matRefDef ? matRefDef.FuelProduction : 0);

    internal static void Modify(CraftingOrder order, int priorityDelta, int amountDelta, CraftMode mode)
        => order.Workstation.World.Events.Post(new CraftingOrderUpdatingEvent((StaticWorld)order.Workstation.World,
                                                                              order.Workstation.Map.ID,
                                                                              order.Id,
                                                                              priorityDelta,
                                                                              amountDelta,
                                                                              mode));

    public record struct ResourceYield(ResourceDef Resource, int Yield) { }
}

[NetworkReplicate(NetworkReplicationMode.Immediate)]
internal record struct CraftingOrderUpdatingEvent(StaticWorld World,
                                                  MapId MapId,
                                                  CraftingOrderId OrderId,
                                                  int PriorityDelta,
                                                  int AmountDelta,
                                                  CraftMode Mode)
    : IWorldEvent, IAuthoritative, ISerializableNewNew<CraftingOrderUpdatingEvent>
{
    public static CraftingOrderUpdatingEvent Create(IDataReader r)
        => new()
        {
            MapId = (MapId)r.ReadInt32(),
            OrderId = (CraftingOrderId)r.ReadInt32(),
            PriorityDelta = r.ReadInt32(),
            AmountDelta = r.ReadInt32(),
            Mode = (CraftMode)r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.MapId)
            .Write(this.OrderId)
            .Write(this.PriorityDelta)
            .Write(this.AmountDelta)
            .Write((int)this.Mode);
}
