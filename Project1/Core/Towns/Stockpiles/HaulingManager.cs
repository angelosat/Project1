using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Simulation;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Plants;
using Project1.Core.Systems.Tools;
using Project1.Core.Towns.Storage;
using Project1.Core.Towns.Zones;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Towns.Stockpiles;

public sealed class HaulingManager : MapComponent
{
    readonly List<Stockpile> _allStockpiles = [];
    readonly Dictionary<ZoneId, Stockpile> _allStockpilesById = [];
    public IReadOnlyList<Stockpile> Stockpiles => this._allStockpiles;

    public IEnumerable<Entity> AllItems => this._allStockpiles.SelectMany(s => s.Items);

    public IEnumerable<Entity> GetItems(ZoneId stockpileId) => stockpileId != ZoneId.Null ? this._allStockpilesById[stockpileId].Items : this.AllItems;

    readonly Dictionary<IntVec3, BlockInventoryHaulingTarget> BlockEntities = [];
    readonly Dictionary<ZoneId, StockpileHaulingTarget> StockpileTargets = [];

    readonly HashSet<IHaulingTarget> _allTargets = [];
    public IReadOnlySet<IHaulingTarget> AllTargets => this._allTargets;
    public IEnumerable<Entity> InventoryItems => this.BlockEntities.Values.SelectMany(comp => comp.Items);

    internal StockpileTrackerManager TrackerManager = new((
        "Ingredients", typeof(MaterialRefinementDef), [
            item => (MaterialRefinementDef)item.Profile,
            item => item.PrimaryMaterial])
    , (
        "Consumables", typeof(ConsumableDef), [
            item => (ConsumableDef)item.Profile,
            //item => item.Consumable.Effect.Def,
            item => item.Consumable.PrimaryEffect,
            item => item.Quality]),(
        "Tools", typeof(GearProfileDef), [
            item => (GearProfileDef) item.Profile,
            item => item.Quality]),
        //("Plants", typeof(PlantSpeciesDef), [item => (PlantSpeciesDef)item.Profile, item => item.Def]),
        ("Plants", typeof(PlantSpeciesDef), [item => item.Def, item => (PlantSpeciesDef)item.Profile]),
        ("Misc", typeof(Def), [])
        )
        ;

    public HaulingManager(MapBase map) : base(map)
    {
        map.Events.ListenTo<ZoneCreatedEvent>(OnZoneCreated);
        map.Events.ListenTo<ZoneDeletedEvent>(OnZoneDeleted);

        map.Events.ListenTo<EntityEnteredZoneEvent>(OnEntityEnteredZone);
        map.Events.ListenTo<EntityExitedZoneEvent>(OnEntityExitedZone);

        map.Events.ListenTo<BlockEntityAddedEvent>(OnBlockEntityAdded);
        map.Events.ListenTo<BlockEntityRemovedEvent>(OnBlockEntityRemoved);

        map.World.Events.ListenTo<EntityStackChangedEvent>(HandleEntityStackChanged);
    }

    private void HandleEntityStackChanged(EntityStackChangedEvent e)
    {
        //this.TrackerManager.Update(e.Entity, e.Entity.StackSize - e.Delta);
        this.TrackerManager.Update(e.Entity, e.Entity.StackSize);
    }

    private void OnBlockEntityRemoved(BlockEntityRemovedEvent e)
    {
        if (this.BlockEntities.TryGetValue(e.Entity.OriginGlobal, out var comp))
            this._allTargets.Remove(comp);
        this.BlockEntities.Remove(e.Entity.OriginGlobal);
    }

    private void OnBlockEntityAdded(BlockEntityAddedEvent e)
    {
        this.TryRegister(e.Entity);
    }

    public IEnumerable<Entity> Get<T>() where T : Def
        => this.TrackerManager.Get<T>();

    //public IEnumerable<Entity> Get(Def def)
    //    => this.TrackerManager.Get(def);

    //public IEnumerable<Entity> GetItems<T>(params Def[] defs) where T : Def
    //    => this.TrackerManager.GetItems<T>(defs);


    public IEnumerable<Entity> GetItems(Def firstKey, params Def[] path)
        => this.TrackerManager.GetItems(firstKey, path);

    private bool TryRegister(BlockEntity be)
    {
        if (!be.TryGetComp<BlockInventoryComp>(out var comp))
            return false;
        var tar = new BlockInventoryHaulingTarget(comp);
        this.BlockEntities.Add(be.OriginGlobal, tar);
        this._allTargets.Add(tar);
        return true;
    }
    private void TryRegister(Stockpile s)
    {
        this._allStockpiles.Add(s);
        this._allStockpilesById[s.ID] = s;
        var tar = new StockpileHaulingTarget(s);
        this._allTargets.Add(tar);
    }
    void Unregister(Stockpile s)
    {
        this._allStockpiles.Remove(s);
        this._allStockpilesById.Remove(s.ID);
        this._allTargets.RemoveWhere(t => t is StockpileHaulingTarget target && target.Stockpile == s);
    }
    private void OnEntityExitedZone(EntityExitedZoneEvent e)
    {
        if (e.Zone is Stockpile stockpile)
            this.UnRegister(e.Entity, stockpile);
    }
    private void OnEntityEnteredZone(EntityEnteredZoneEvent e)
    {
        if (e.Zone is Stockpile stockpile)
            if (stockpile.Accepts(e.Entity))
                this.Register(e.Entity, stockpile);
    }

    private void Register(Entity item, Stockpile stockpile)
    {
        stockpile.AcceptedItems.Add(item);
        //this.Tracker.Add(item);
        this.TrackerManager.Add(item);
    }
    private void UnRegister(Entity item, Stockpile stockpile)
    {
        if (stockpile.AcceptedItems.Remove(item))
            this.TrackerManager.Remove(item);

    }
    protected internal override void ResolveReferences()
    {
        var zonemanager = this.Map.Town.ZoneManager;
        var stockpiles = zonemanager.GetZones<Stockpile>();
        foreach (var s in stockpiles)
            TryRegister(s);
    }

    internal override void Scan(BlockEntity be)
    {
        this.TryRegister(be);
    }
    internal override void Scan(Entity entity)
    {
        var zonemanager = this.Map.Town.ZoneManager;

        if (!zonemanager.CellsToZones.TryGetValue(entity.Cell.Below, out var zone))
            return;
        if (zone is Stockpile sp && sp.Accepts(entity))
            this.Register(entity, sp);
    }
    private void OnZoneDeleted(ZoneDeletedEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;
        //this._allStockpiles.Remove(stockpile);
        //this._allStockpilesById.Remove(stockpile.ID);
        //this.StockpileTargets.Remove(stockpile.ID);
        this.Unregister(stockpile);
    }
    private void OnZoneCreated(ZoneCreatedEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;
        this.TryRegister(stockpile);
        //this._allStockpiles.Add(stockpile);
        //this._allStockpilesById[stockpile.ID] = stockpile;
        //this.StockpileTargets.Add(stockpile.ID, new(stockpile));
    }
    public override void Tick() { }
}
