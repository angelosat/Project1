using Project1.Core.Animations;
using Project1.Core.Blocks;
using Project1.Core.Blocks.Comps;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Skills;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Crafting;

public enum CraftMode
{
    FixedAmount,       // Craft X times
    StockpileLimit,    // Craft until stockpile has at least X
    Infinite           // Craft forever
}

public sealed class CraftingOrder : IListable, ISaveableNewNew<CraftingOrder>, ISerializableNew<CraftingOrder>
{
    static public readonly CraftMode[] AllModes = [CraftMode.FixedAmount, CraftMode.StockpileLimit, CraftMode.Infinite];

    int _amount = 1;
    readonly Dictionary<BoneDef, MaterialDef[]> AcceptableMaterials = [];
    public HashSet<int> AllowedActors = [];
    public bool Enabled;
    public Dictionary<BoneDef, HashSet<MaterialDef>> Filters = [];
    public CraftMode Mode
    {
        get;
        set
        {
            var prevMode = field;
            field = value;
            if (prevMode != field)
                this.Notifier.Notify();
        }
    }
    internal ChangeNotifier Notifier = new();
    public Dictionary<BoneDef, CraftingRule> Rules = [];
    public int SkillFilter;
    public AddOrderRequest Source;
    internal Entity UnfinishedItem;

    int? _currentAmount;
    internal int CurrentAmount => _currentAmount ??= this.WorkstationCapability.Worker.GetAmountInStockpilesByFilter(this) ?? 0;
    internal void MarkDirty() => this._currentAmount = null;

    CraftingOrder(Def recipe, WorkstationCapabilityDef capability)
    {
        this.WorkstationCapability = capability;
        this.ProductDef = recipe;
        this.CreateFilters();
    }
    public CraftingOrder(int id, BlockWorkstationComp owner, Def recipe, WorkstationCapabilityDef capability) : this(recipe, capability)
    {
        this.Id = id;
        this.Skill = capability.Worker.CraftingSkill;
        this.Workstation = owner;
    }
    public CraftingOrder(int id, BlockWorkstationComp owner, MaterialRefinementDef refinement)
    {
        this.Id = id;
        this.Skill = refinement.MaterialType.SkillToRefine;
        this.Refinement = refinement;
        this.Workstation = owner;
    }

    public int TargetAmount//; // X for FixedAmount or StockpileLimit, ignored for Infinite
    {
        get => field;
        set
        {
            var prevValue = field;
            field = Math.Max(value, 0);
            if (field != prevValue)
                this.Notifier.Notify();
        }
    } = 1;
    public EntityRefId CurrentWorker
    {
        get => field;
        set
        {
            field = value;
            this.Notifier.Notify();
            this.Workstation?.Map.Events.Post(new CraftingOrderUpdatedNew(this.Workstation.Map.ID, this.Id));

        }
    }
    public CraftingOrderId Id { get; private set; }
    public bool IsDisposed { get; private set; }
    public string LabelReadable => this.Source.GetLabel();
    public int MinMastery
    {
        get => field;
        set
        {
            field = value;
            this.Notifier.Notify();
        }
    }
    public bool Pending => !this.IsDisposed && (this.Mode == CraftMode.Infinite || this.Mode == CraftMode.FixedAmount && this.TargetAmount > 0);
    public Def? ProductDef { get; internal set; }
    public MaterialRefinementDef Refinement { get; init; }
    public SkillDef Skill { get; init; }
    public BlockWorkstationComp Workstation { get; internal set; }
    public WorkstationCapabilityDef WorkstationCapability { get; internal set; }

    public bool CanActorPerform(Actor actor)
    {
        if (!this.Enabled) return false;
        if (this!.AllowedActors.Contains(actor.RefId)) return false;
        if (actor.Skills.GetSkill(this.Skill).Level < this.SkillFilter) return false;
        return true;
    }
    public void ChangePriority(int priorityDelta)
    {
        if (priorityDelta > 0)
            this.Workstation.MoveDown(this);
        else if (priorityDelta < 0)
            this.Workstation.MoveUp(this);
    }
    public bool CheckFuelReq()
    {
        var (resource, value) = this.WorkstationCapability.Worker.ResourceConsumption;
        if (resource == null)
            return true;
        var workstation = this.Workstation.Parent;
        var currentResource = workstation.GetComp<BlockResourcesComp>().GetValue(resource);
        return value <= currentResource;
    }
    public static CraftingOrder Create(SaveTag tag)
    {
        var domain = tag.LoadDef<WorkstationCapabilityDef>("Domain");
        var order = new CraftingOrder(null, domain);
        if (tag.TryLoadInt("Id", out var id)) order.Id = id;
        if (tag.TryLoadDef<Def>("Product", out var product)) order.ProductDef = product;

        if (tag.TryLoadInt("Mode", out var mode)) order.Mode = (CraftMode)mode;
        if (tag.TryLoadInt("Amount", out var amount)) order.TargetAmount = amount;
        if (tag.TryLoadNew<AddOrderRequest>("Source", out var source))
            order.Source = source;
        return order;
    }
    public static CraftingOrder Create(IDataReader r)
    {
        var domain = r.ReadDef<WorkstationCapabilityDef>();
        return new CraftingOrder(null, domain).Read(r);
    }
    // Helper to get cached acceptable materials (dynamic filters)
    public (MaterialDef Material, Def Form)[] GetAcceptableMaterialForms(BoneDef bone)
    {
        var rule = this.Rules[bone];

        var array = rule.MaterialTypes
            .SelectMany(mt => MaterialSystem.MaterialsByType[mt])
            .SelectMany(p => rule.Profiles, (m, p) => (m, p)).ToArray();
        return array;
    }
    public IEnumerable<BoneDef> GetBoneLayout() => this.WorkstationCapability.Worker.GetBoneLayout();
    public Control GetListControlGui()
    {
        return new CraftingOrder_Gui(this, 100);
    }
    public Control GetListControlGui(int availableWidth)
        => new CraftingOrder_Gui(this, availableWidth);
    public bool IsAllowed(BoneDef bone, MaterialDef mat) => !this.Filters[bone].Contains(mat);
    public bool IsAllowed(BoneDef bone, MaterialTypeDef form) => MaterialSystem.MaterialsByType[form].All(mat => !this.Filters[bone].Contains(mat));
    public OrderFeasibilityResult IsFeasibleNew(
        IReadOnlyList<Entity> candidates,
        HashSet<IntVec3> excludedSlots,
        Entity preferredEntity // usually the carried item, or null
    )
    {
        var result = new OrderFeasibilityResult();

        // 1. Build pool by material
        var pool = new Dictionary<(MaterialDef, Def), MaterialPoolEntry>();
        foreach (var e in candidates)
        {
            if (e.Profile is null)
                continue; // ignore items with null profile, for now
            if (!pool.TryGetValue((e.PrimaryMaterial, e.Profile), out var entry))
            {
                entry = new MaterialPoolEntry();
                pool[(e.PrimaryMaterial, e.Profile)] = entry;
            }
            entry.Available += e.StackSize;
            entry.Candidates.Add(e);
        }


        // 2. Sort rules by restrictiveness (fewest valid materials first)
        var sortedRules = this.Rules.Values
            .OrderBy(rule => this.GetAcceptableMaterials(rule.Bone).Length);

        // 3. Allocate each slot
        foreach (var rule in sortedRules)
        {
            var acceptableMaterials = this.GetAcceptableMaterials(rule.Bone);

            // 3a. Check if slot already satisfied by in-slot entity
            var (slotCell, slotEntities) = this.GetEntitiesAtWorkstationSlot(rule.Bone);
            if (slotEntities.FirstOrDefault(e => rule.Matches(e, out _)) is Entity inSlot)
            {
                result.ArmedSlots.Add((slotCell, inSlot));
                continue;
            }

            // Skip this slot if it’s excluded (already being deposited into by another actor)
            if (excludedSlots.Contains(slotCell))
                continue;

            if (preferredEntity != null &&
                rule.Matches(preferredEntity, out _) &&
                pool.TryGetValue((preferredEntity.PrimaryMaterial, preferredEntity.Profile), out var entry) &&
                entry.Available > 0)
            {
                entry.Available -= rule.Quantity;

                // Record allocation
                result.Allocations.Add(new OrderFeasibilityResult.Allocation
                {
                    Entity = preferredEntity,
                    Slot = slotCell,
                    Quantity = Math.Min(rule.Quantity, preferredEntity.StackSize),
                    Bone = rule.Bone
                });
                continue;
            }

            //// 3c. Consume from pool
            var acceptable = this.GetAcceptableMaterialForms(rule.Bone);
            var matchedMaterialForm = acceptable
                .FirstOrDefault(mf => pool.TryGetValue(mf, out var entry) && entry.Available >= rule.Quantity);

            if (matchedMaterialForm == default)
            {
                result.State = CraftingOrderState.NotEnoughItems;
                return result;
            }

            var matEntry = pool[matchedMaterialForm];
            matEntry.Available -= rule.Quantity;

            // 3d. Pick candidate entity to satisfy this slot
            var nextEntity = matEntry.Candidates.First();
            var allocatedQuantity = Math.Min(rule.Quantity, nextEntity.StackSize);

            result.Allocations.Add(new OrderFeasibilityResult.Allocation
            {
                Entity = nextEntity,
                Slot = slotCell,
                Quantity = allocatedQuantity,
                Bone = rule.Bone
            });
        }

        // 4. Determine overall state
        result.State =
            result.ArmedSlots.Count == this.Rules.Count
                ? CraftingOrderState.ReadyToCraft
                : CraftingOrderState.NeedsTransfer;

        return result;
    }
    public OrderFeasibilityResult IsFeasibleNewPrevious(IReadOnlyList<Entity> candidates)
    {
        var result = new OrderFeasibilityResult();

        // 1. Build pool by material
        var pool = new Dictionary<MaterialDef, MaterialPoolEntry>();
        foreach (var e in candidates)
        {
            if (!pool.TryGetValue(e.PrimaryMaterial, out var entry))
            {
                entry = new MaterialPoolEntry();
                pool[e.PrimaryMaterial] = entry;
            }
            entry.Available += e.StackSize;
            entry.Candidates.Add(e);
        }

        // 2. Sort rules by restrictiveness (fewest valid materials first)
        var sortedRules = this.Rules.Values
            .OrderBy(rule => this.GetAcceptableMaterials(rule.Bone).Length);

        // 3. Allocate each slot
        foreach (var rule in sortedRules)
        {
            var acceptableMaterials = this.GetAcceptableMaterials(rule.Bone);

            // 3a. Check if slot already satisfied by in-slot entity
            var (slotCell, slotEntities) = this.GetEntitiesAtWorkstationSlot(rule.Bone);
            if (slotEntities.FirstOrDefault(e => rule.Matches(e, out _)) is Entity inSlot)
            {
                result.FilledSlots.Add(slotCell);
                continue;
            }

            // 3b. Find a material that can satisfy this slot
            var matchedMaterial = acceptableMaterials
                .FirstOrDefault(m => pool.TryGetValue(m, out var p) && p.Available >= rule.Quantity);

            if (matchedMaterial == null)
            {
                result.State = CraftingOrderState.NotEnoughItems;
                return result; // slot impossible → order impossible
            }

            // 3c. Consume from pool
            var matEntry = pool[matchedMaterial];
            matEntry.Available -= rule.Quantity;

            // 3d. Pick candidate entity to satisfy this slot
            var nextEntity = matEntry.Candidates.First();
            var allocatedQuantity = Math.Min(rule.Quantity, nextEntity.StackSize);

            result.Allocations.Add(new OrderFeasibilityResult.Allocation
            {
                Entity = nextEntity,
                Slot = slotCell,
                Quantity = allocatedQuantity,
                Bone = rule.Bone
            });
        }

        // 4. Determine overall state
        result.State = result.FilledSlots.Count == this.Rules.Count
            ? CraftingOrderState.ReadyToCraft
            : CraftingOrderState.NeedsTransfer;

        return result;
    }
    public CraftingOrder Read(IDataReader r)
    {
        if (r.ReadBoolean())
            this.ProductDef = r.ReadDef();
        this.Id = r.ReadInt32();
        this.Source = r.Read<AddOrderRequest>();
        this.Sync(r);
        return this;
    }
    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        //this.Id.Save(tag, "Id");
        tag.Save("Id", this.Id);
        ((int)this.Mode).Save(tag, "Mode");
        this.TargetAmount.Save(tag, "Amount");
        this.ProductDef?.Save(tag, "Product");
        this.WorkstationCapability.Save(tag, "Domain");
        tag.Save("Source", this.Source);
        return tag;
    }
    public bool ShouldQueue(int currentStock)
    {
        return this.Mode switch
        {
            CraftMode.FixedAmount => this.TargetAmount > 0,
            CraftMode.StockpileLimit => currentStock < this.TargetAmount,
            CraftMode.Infinite => true,
            _ => false
        };
    }
    public bool TryConsumeFuel()
    {
        var (resource, value) = this.WorkstationCapability.Worker.ResourceConsumption;
        if (resource == null)
            return true;
        var workstation = this.Workstation.Parent;
        var comp = workstation.GetComp<BlockResourcesComp>();
        if (comp.GetValue(resource) < value)
            return false;
        comp.ApplyDelta(resource, -value);
        return true;
    }
    public void Write(IDataWriter w)
    {
        w.Write(this.WorkstationCapability);

        var hasProduct = this.ProductDef is not null;
        w.Write(hasProduct);
        if (hasProduct)
            w.Write(this.ProductDef);
        w.Write(this.Id);
        w.Write(this.Source);
        this.Sync(w);
    }

    internal void CompletedBy(Actor actor)
    {
        //this.CurrentWorker = EntityRefId.Null;
        if (this.Mode == CraftMode.FixedAmount) this.TargetAmount--;
        this.Workstation.Map.Events.Post(new CraftOrderUpdatedEvent(this));
        this.Workstation.Map.Events.Post(new CraftOrderCompletedEvent(this, actor));
    }
    internal Entity CreateProduct(Actor actor, IEnumerable<Entity> ingredients)
    {
        //var quality = CraftingManager.GetCrafingQuality(actor, this);
        var product = this.WorkstationCapability.Worker.CreateProduct(actor, this, ingredients);//, quality);
        //product.Author = actor;
        return product;
    }
    internal void Dispose() => this.IsDisposed = true;
    internal EntityCreationRequest GetCreationRequest()
    {
        //return new EntityCreationRequest(this.ProductDef, null, stackSize: 1);
        return new EntityCreationRequest(this.ProductDef, null, stackSize: this.WorkstationCapability.Worker.GetOutputStackSize(this.ProductDef));
    }
    internal void Sync(IDataWriter w)
    {
        w.Write((int)this.Mode);
        w.Write(this.TargetAmount);
        w.Write(this.MinMastery);
        w.Write(this.CurrentWorker);
    }
    internal void Sync(IDataReader r)
    {
        this.Mode = (CraftMode)r.ReadInt32();
        this.TargetAmount = r.ReadInt32();
        this.MinMastery = r.ReadInt32();
        this.CurrentWorker = r.ReadId<EntityRefId>();
    }
    internal void Toggle(BoneDef bone, MaterialTypeDef form, MaterialDef material)
    {
        var filters = this.Filters[bone];
        if (material is not null)
        {
            if (!filters.Remove(material))
                filters.Add(material);
        }
        else
        {
            var allMats = MaterialSystem.MaterialsByType[form];
            if (allMats.Any(filters.Contains))
                foreach (var mat in allMats)
                    filters.Remove(mat);
            else
                foreach (var mat in allMats)
                    filters.Add(mat);
        }
        this.CacheAcceptableMaterials(bone);
        this.Workstation.Map.Events.Post(new CraftOrderUpdatedEvent(this));
    }

    private void CacheAcceptableMaterials(BoneDef bone)
    {
        this.AcceptableMaterials[bone] =
                            [.. this.Rules[bone].MaterialTypes.SelectMany(mt=>
                            MaterialSystem.MaterialsByType[mt]
                                .Where(m => !this.Filters[bone].Contains(m)))];
    }
    void CreateFilters()
    {
        foreach (var rule in this.WorkstationCapability.Worker.GetCraftingRulesStruct(this.ProductDef))
        {
            this.Rules.Add(rule.Bone, rule);
            this.Filters.Add(rule.Bone, []);
            this.CacheAcceptableMaterials(rule.Bone);
        }
    }
    // Helper to get cached acceptable materials (dynamic filters)
    private MaterialDef[] GetAcceptableMaterials(BoneDef bone)
    {
        if (!this.AcceptableMaterials.TryGetValue(bone, out var mats))
        {
            var rule = this.Rules[bone];
            mats =
                [.. rule.MaterialTypes.SelectMany(t => MaterialSystem.MaterialsByType[t].Where(m => !this.Filters[bone].Contains(m)))];
            this.AcceptableMaterials[bone] = mats;
        }
        return mats;
    }
    (IntVec3 cell, IEnumerable<Entity> cellEntities) GetEntitiesAtWorkstationSlot(BoneDef bone)
    {
        var slots = this.Workstation.Parent.CellsOccupied.ToArray();
        var rules = this.WorkstationCapability.Worker.GetCraftingRulesStruct(this.ProductDef).ToList();
        var slotId = rules.FindIndex(r => r.Bone == bone);
        var slot = slots[slotId].Above;
        return (slot, this.Workstation.Map.GetEntitiesAt(slot));
    }

    public enum CraftingOrderState
    {
        NotEnoughItems,      // No ingredients available at all
        NeedsTransfer,       // Ingredients exist on the map but not in slots
        ReadyToCraft         // All required ingredients are already in slots
    }

    sealed class MaterialPoolEntry
    {
        public int Available;
        public List<Entity> Candidates = new();
        public MaterialRefinementDef Form;
        public Dictionary<Entity, int> Remaining = new();
    }
    /// <summary>
    /// Result returned to planner
    /// </summary>
    public class OrderFeasibilityResult
    {
        public List<Allocation> Allocations = new();
        // Slots that already contain valid ingredients
        public List<(IntVec3 Slot, Entity Entity)> ArmedSlots = new();
        public List<IntVec3> FilledSlots = new(); // slots already satisfied
        public CraftingOrderState State;

        public struct Allocation
        {
            public BoneDef Bone;
            public Entity Entity;
            public int Quantity;
            public IntVec3 Slot;
        }
    }
}