using Project1.Core.Blocks;
using Project1.Core.Input;
using Project1.Core.Legacy.Crafting.Blocks;
using Project1.Core.Loot;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Core.Towns.Designations;
using Project1.Core.UI.Blocks;
using Project1.Framework;
using Project1.Framework.Input;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Project1.Core.Towns.Constructions;

public sealed class ConstructionManager : TownComp
{
    static readonly IHotkey HotkeyBuild;
    public static readonly QuickButton IconCancel = new QuickButton(Icon.X, KeyBind.Cancel) { HoverText = "Cancel designation" };
    static readonly Lazy<GuiConstructionsBrowser> WindowBuild = new();

    bool _dirty = true;
    readonly Dictionary<bool, HashSet<BlockConstructionComp>> _snapshotByReadiness = new() { { false, new() }, { true, new() } };
    readonly HashSet<BlockConstructionComp> DesignationEntities = [];
    readonly HashSet<IntVec3> DesignationLocations = [];
    readonly Dictionary<IntVec3, ConstructionParams> PendingDesignations = [];

    public ConstructionManager(Town town)
    {
        this.Town = town;
        this.Town.Map.Events.ListenTo<CellsInvalidatedEvent>(this.OnBlocksChanged);
        this.Town.Map.Events.ListenTo<ConstructionReadyEvent>(this.OnConstructionReady);
        this.Town.Map.Events.ListenTo<BlockEntityAddedEvent>(this.OnBlockEntityAdded);
        this.Town.Map.Events.ListenTo<BlockEntityRemovedEvent>(this.OnBlockEntityRemoved);
    }
    static ConstructionManager()
    {
        HotkeyBuild = HotkeySettings.RegisterHotkey(ToolManagement.HotkeyCategoryManagement, "Build", ToggleConstructionWindow, System.Windows.Forms.Keys.B);
    }

    public override string Name => "Constructions";
    GroupBox PendingDesignationLabel => field ??= new GroupBox();

    internal HashSet<BlockConstructionComp> GetConstructionsReady()
    {
        if (this._snapshotByReadiness is null || this._dirty)
            this.CacheReadiness();
        return this._snapshotByReadiness[true];
    }
    internal HashSet<BlockConstructionComp> GetConstructionsUnready()
    {
        if (this._snapshotByReadiness is null || this._dirty)
            this.CacheReadiness();
        return this._snapshotByReadiness[false];
    }
    internal IEnumerable<BlockConstructionComp> GetReadyForConstruction()
    {
        return this.DesignationEntities.Where(e => e.IsReady && e.Parent.CellsOccupied.All(this.IsSupported));
    }
    internal bool IsDesignatedConstruction(IntVec3 vector3)
    {
        return this.DesignationLocations.Contains(vector3);
    }
    internal bool IsDesignatedConstruction(BlockConstructionComp comp)
    {
        return this.DesignationEntities.Contains(comp);
    }
    internal bool IsSupported(IntVec3 global)
    {
        if (!this.IsDesignatedConstruction(global))
            return false;
        return this.Map.IsAdjacentToSolid(global);
    }
    internal override IEnumerable<(Func<string>, Action)> OnQuickMenuCreated()
    {
        yield return (() => $"Build [{HotkeyBuild.GetLabel()}]", () => WindowBuild.Value.Toggle());
    }
    internal /*override*/ void OnTargetSelected(IUISelection info, InteractionTarget targetArgs)
    {
        var global = (IntVec3)targetArgs.Global;
        if (this.PendingDesignations.TryGetValue(global, out var pending))
        {
            info.AddInfo(this.UpdatePendingDesignationLabel(pending));
        }
    }
    internal void Register(BlockConstructionComp comp)
    {
        this.DesignationEntities.Add(comp);

        foreach (var cell in comp.Parent.CellsOccupied)
            this.DesignationLocations.Add(cell);

        this._dirty = true;
    }
    internal override void ResolveReferences()
    {
        foreach (var blockentity in this.Map.BlockEntities)
        {
            if (blockentity.Comps.TryGetComp<BlockConstructionComp>(out var comp))
            {
                this.DesignationEntities.Add(comp);
                foreach (var pos in blockentity.CellsOccupied)
                    this.DesignationLocations.Add(pos);
            }
        }
    }
    internal void Unregister(BlockConstructionComp comp)
    {
        this.DesignationEntities.Remove(comp);

        foreach (var cell in comp.Parent.CellsOccupied)
            this.DesignationLocations.Remove(cell);

        this._dirty = true;
    }

    void CacheReadiness()
    {
        // TODO incremental tracking
        _snapshotByReadiness[false].Clear();
        _snapshotByReadiness[true].Clear();
        foreach (var e in this.DesignationEntities)
        {
            if (e.IsReady && e.Parent.CellsOccupied.Any(this.IsSupported))
                _snapshotByReadiness[true].Add(e);
            else
                _snapshotByReadiness[false].Add(e);
        }
    }
    private void OnBlockEntityAdded(BlockEntityAddedEvent e)
    {
        if (!e.Entity.HasComp<BlockConstructionComp>())
            return;
        this.Town.DesignationManager.AddCells(DesignationDefOf.Construct, e.Entity.CellsOccupied, false);
        //this.Town.DesignationManager.AddBlockEntities(DesignationDefOf.Construct, [e.Entity], false);
    }
    private void OnBlockEntityRemoved(BlockEntityRemovedEvent e)
    {
        if (!e.Entity.HasComp<BlockConstructionComp>())
            return;
        this.Town.DesignationManager.RemoveInternal(e.Entity.CellsOccupied);
    }
    void OnBlocksChanged(CellsInvalidatedEvent e)
    {
        foreach (var pos in e.Positions)
        {

            if (!this._dirty)
                foreach (var n in pos.GetAdjacentLazy())
                {
                    if (!this.Map.IsInBounds(n))
                        continue;
                    var entity = this.Map.GetBlockEntity(n);
                    if (entity != null &&
                        entity.Comps.TryGetComp<BlockConstructionComp>(out var comp)
                        && this.DesignationEntities.Contains(comp))
                        this._dirty = true;
                }
        }
    }
    private void OnConstructionReady(ConstructionReadyEvent e)
    {
        if (!this.DesignationEntities.Contains(e.Source))
            throw new KeyNotFoundException($"Received {nameof(ConstructionReadyEvent)} for non-registered construction designation");
        this._dirty = true;
    }
    private static void ToggleConstructionWindow()
    {
        WindowBuild.Value.ToggleSmart();
    }
    GroupBox UpdatePendingDesignationLabel(ConstructionParams pending)
    {
        this.PendingDesignationLabel.ClearControls();
        this.PendingDesignationLabel.AddControlsLineWrap(Label.ParseNewNew("Pending Construction: ", pending));
        return this.PendingDesignationLabel;
    }

    class ConstructionParams : Inspectable, ISaveable, ISerializableNew<ConstructionParams>
    {
        public IntVec3 Global;
        public int Orientation;
        public ProductMaterialPair Product;

        public ConstructionParams()
        {

        }
        public ConstructionParams(IntVec3 global, int orientation, ProductMaterialPair product)
        {
            this.Global = global;
            this.Orientation = orientation;
            this.Product = product;
        }

        public override string LabelReadable => this.Product.Block.LabelReadable;

        public static ConstructionParams Create(IDataReader r) => new ConstructionParams().Read(r);
        public ISaveable Load(SaveTag tag)
        {
            this.Global = tag.LoadIntVec3("Global");
            this.Product = new ProductMaterialPair(tag["Product"]);
            this.Orientation = tag.GetValue<int>("Orientation");
            return this;
        }
        public ConstructionParams Read(IDataReader r)
        {
            this.Global = r.ReadIntVec3();
            this.Orientation = r.ReadInt32();
            this.Product = new(r);
            return this;
        }
        public SaveTag Save(string name = "")
        {
            var tag = new SaveTag(SaveTag.Types.Compound, name);
            this.Global.Save(tag, "Global");
            this.Orientation.Save(tag, "Orientation");
            this.Product.Save(tag, "Product");
            return tag;
        }
        public void Write(IDataWriter w)
        {
            w.Write(this.Global);
            w.Write(this.Orientation);
            this.Product.Write(w);
        }
    }
}