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
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Towns.Stockpiles;

public sealed class HaulingManager : MapComponent
{
    readonly List<Stockpile> _allStockpiles = [];
    readonly Dictionary<ZoneId, Stockpile> _allStockpilesById = [];
    readonly HashSet<IHaulingTarget> _allTargets = [];
    readonly Dictionary<IntVec3, BlockInventoryHaulingTarget> BlockEntities = [];
    readonly Dictionary<ZoneId, StockpileHaulingTarget> StockpileTargets = [];
    internal StockpileTrackerManager TrackerManager = new((
        "Ingredients", typeof(MaterialRefinementDef), [
            item => (MaterialRefinementDef)item.Profile,
            item => item.PrimaryMaterial])
    , (
        "Consumables", typeof(ConsumableDef), [
            item => (ConsumableDef)item.Profile,
            item => item.Consumable.PrimaryEffect,
            item => item.Quality]), (
        "Tools", typeof(GearProfileDef), [
            item => (GearProfileDef) item.Profile,
            item => item.Quality]),
        ("Plants", typeof(PlantSpeciesDef), [/*item => item.Def, */item => (PlantSpeciesDef)item.Profile]),
        ("Misc", typeof(Def), [])
        )
        ;

    public HaulingManager(MapBase map) : base(map)
    {
        map.World.Events.ListenTo<ZoneCreatedEvent>(OnZoneCreated);
        map.World.Events.ListenTo<ZoneDeletedEvent>(OnZoneDeleted);

        //map.Events.ListenTo<EntityEnteredZoneEvent>(OnEntityEnteredZone);
        //map.Events.ListenTo<EntityExitedZoneEvent>(OnEntityExitedZone);

        map.Events.ListenTo<BlockEntityAddedEvent>(OnBlockEntityAdded);
        map.Events.ListenTo<BlockEntityRemovedEvent>(OnBlockEntityRemoved);

        //map.World.Events.ListenTo<EntityStackChangedEvent>(HandleEntityStackChanged);
    }

    public IEnumerable<Entity> AllItems => this._allStockpiles.SelectMany(s => s.Items);
    public IReadOnlySet<IHaulingTarget> AllTargets => this._allTargets;
    public IEnumerable<Entity> InventoryItems => this.BlockEntities.Values.SelectMany(comp => comp.Items);
    public IReadOnlyList<Stockpile> Stockpiles => this._allStockpiles;

    public IEnumerable<Entity> Get<T>() where T : Def
        => this.TrackerManager.Get<T>();
    public IEnumerable<Entity> GetItems(ZoneId stockpileId) => stockpileId != ZoneId.Null ? this._allStockpilesById[stockpileId].Items : this.AllItems;
    public IEnumerable<Entity> GetItems(Def firstKey, params Def[] path)
        => this.TrackerManager.GetItems(firstKey, path);
    public int Count(Def firstKey, params Def[] path)
        => this.TrackerManager.Count(firstKey, path);
    public override void Tick() { }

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

    //private void HandleEntityStackChanged(EntityStackChangedEvent e)
    //{
    //    //this.TrackerManager.Update(e.Entity, e.Entity.StackSize);
    //    this.TrackerManager.Update(e.Entity, e.PrevValue);
    //}
    private void OnBlockEntityAdded(BlockEntityAddedEvent e)
    {
        this.TryRegister(e.Entity);
    }
    private void OnBlockEntityRemoved(BlockEntityRemovedEvent e)
    {
        if (this.BlockEntities.TryGetValue(e.Entity.Cell, out var comp))
            this._allTargets.Remove(comp);
        this.BlockEntities.Remove(e.Entity.Cell);
    }
    //private void OnEntityEnteredZone(EntityEnteredZoneEvent e)
    //{
    //    if (e.Zone is Stockpile stockpile)
    //        if (stockpile.Accepts(e.Entity))
    //            this.Register(e.Entity, stockpile);
    //}
    //private void OnEntityExitedZone(EntityExitedZoneEvent e)
    //{
    //    if (e.Zone is Stockpile stockpile)
    //        this.UnRegister(e.Entity, stockpile);
    //}
    private void OnZoneCreated(ZoneCreatedEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;
        this.TryRegister(stockpile);
    }
    private void OnZoneDeleted(ZoneDeletedEvent e)
    {
        if (e.Zone is not Stockpile stockpile)
            return;
        this.Unregister(stockpile);
    }
    internal bool Register(Entity item, Stockpile stockpile)
    {
        if (!stockpile.AcceptedItems.Add(item))
            return false;
        return this.TrackerManager.Add(item);
    }
    private bool TryRegister(BlockEntity be)
    {
        if (!be.TryGetComp<BlockInventoryComp>(out var comp))
            return false;
        var tar = new BlockInventoryHaulingTarget(comp);
        this.BlockEntities.Add(be.Cell, tar);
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
    internal bool Unregister(Entity item, Stockpile stockpile)
    {
        if (!stockpile.AcceptedItems.Remove(item))
            return false;
        return this.TrackerManager.Remove(item);
    }

    protected internal override void ResolveReferences()
    {
        var zonemanager = this.Map.Town.ZoneManager;
        var stockpiles = zonemanager.GetZones<Stockpile>();
        foreach (var s in stockpiles)
            TryRegister(s);
    }
}
