using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Networking;
using Project1.Core.Simulation;
using Project1.Core.Systems.Inventory;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;

public sealed class ItemPreferenceManager : EventOwner, ISaveable, ISerializableNew<ItemPreferenceManager>
{

    readonly Actor Actor;

    readonly Dictionary<EntityRefId, ItemBias> ItemBiases = [];

    readonly ChangeNotifier Notifier = new();

    readonly Dictionary<ItemRoleKey, (Entity item, float score)> PreCommitScanCacheNew = [];

    readonly Dictionary<EntityRefId, List<ItemPrefNew>> PrefsByItem = [];

    Dictionary<ItemRoleKey, ItemPrefNew> PrefsByRole = [];

    readonly Dictionary<EntityRefId, int> TempIgnore = [];

    readonly HashSet<EntityRefId> ToDiscard = [];
    readonly Dictionary<EntityRefId, List<ItemPrefNew>> WishlistByItem = [];

    readonly Dictionary<ItemRoleKey, ItemPrefNew> WishlistByRole = [];

    public ItemPreferenceManager() { }

    public ItemPreferenceManager(Actor actor) : this()
    {
        this.Actor = actor;
    }

    event Action<ItemPrefNew> PrefRemoved;

    event Action<ItemPrefNew> PrefUpdated;

    void BuildItemsToPrefsCache()
    {
        this.PrefsByItem.Clear();
        foreach (var pref in this.PrefsByRole.Values)
        {
            if (!this.PrefsByItem.TryGetValue(pref.ItemId, out var roleList))
                this.PrefsByItem[pref.ItemId] = roleList = [];
            roleList.Add(pref);
        }
    }

    private bool CompareNew(ItemRoleKey key, float score)
    {
        if (this.PreCommitScanCacheNew.TryGetValue(key, out var cached)
            && score <= cached.score)
            return false;

        if (this.PrefsByRole.TryGetValue(key, out var committed)
            && score <= committed.InventoryScore)
            return false;

        return true;
    }

    private bool CompareOnlyWithCommited(ItemRoleKey key, float score)
    {
        if (this.PrefsByRole.TryGetValue(key, out var committed)
            && score <= committed.InventoryScore)
            return false;

        return true;
    }

    private bool CompareWished(ItemRoleKey key, float score)
    {
        if (this.WishlistByRole.TryGetValue(key, out var committed)
            && score <= committed.InventoryScore)
            return false;

        return true;
    }

    Window GetGui()
    {
        var table = new Table<ItemPrefNew>()
            .AddColumn("role", 128, p => new Label(p.Key.RoleDef.LabelReadable))
            //.AddColumn("item", 64, p => new Label(() => p.Item?.LabelReadable ?? "none", () => p.Item?.Select()))
            .AddColumn("item", 64, p => new Label(() => this.Actor.World.Resolve(p.ItemId)?.LabelReadable ?? "none", () => this.Actor.World.Resolve(p.ItemId)?.Select()))
            .AddColumn("score", 32, p => new Label(() => p.InventoryScore.ToString()));
        table.AddItems(this.PrefsByRole.Values);

        this.PrefUpdated += addOrUpdate;
        this.PrefRemoved += table.RemoveItem;

        void addOrUpdate(ItemPrefNew pref)
        {
            if (table.GetControlFromItem(pref) is Control control)
                control.Invalidate(true);
            else
                table.AddItem(pref);
        }

        var box = new ScrollableBoxNewNewNew(table, table.RowWidth, 200, ScrollModes.Vertical)
            .ToWindow($"{this.Actor.Name}'s Item Preferences");
        box.HideAction = () =>
        {
            this.PrefUpdated -= table.AddItem;
            this.PrefRemoved -= table.RemoveItem;
        };
        return box;
    }

    //private void OnEntityDisposed(EntityDisposedEvent e)
    //{
    //    if (e.Entity == this.Actor)
    //        return;

    //    if (this.Actor.Net?.IsClient == true)
    //        return;

    //    this.RemovePreferencesForItemNew(e.Entity.RefId);
    //}

    //private void OnInventoryItemAdded(InventoryItemAddedEvent e)
    //{
    //    if (this.Actor.Net.IsClient)
    //        return;
    //    if (e.Actor != this.Actor)
    //        return;
    //    this.TryCommitNew(e.Item);
    //}

    void RemoveFromItemsToPrefsNew(ItemPrefNew pref)
    {
        //var item = this.Resolve(pref.ItemRefId);
        if (!this.PrefsByItem.TryGetValue(pref.ItemId, out var list))
            return;

        list.RemoveAll(p => p.Key == pref.Key);

        if (list.Count == 0)
            this.PrefsByItem.Remove(pref.ItemId);
    }

    private void RemoveFromWishlist(Entity item)
        => this.RemoveFromWishlist(item.RefId);

    private void RemoveFromWishlist(EntityRefId itemId)
    {
        if (!this.WishlistByItem.TryGetValue(itemId, out var list))
            return;
        foreach (var pref in list)
            this.WishlistByRole.Remove(pref.Key);
        this.WishlistByItem.Remove(itemId);
    }

    private void RemovePreferencesForItem(EntityRefId itemId)
    {
        if (!this.PrefsByItem.TryGetValue(itemId, out var prefs))
            return;

        List<(ItemRoleKey role, EntityRefId oldItem, EntityRefId newItem, int score)> deltas = [];

        foreach (var pref in prefs)
        {
            this.PrefsByRole.Remove(pref.Key);
            this.PrefRemoved?.Invoke(pref);

            deltas.Add((pref.Key, itemId, EntityRefId.Null, 0));
        }

        this.PrefsByItem.Remove(itemId);

        this.Notifier.Notify();
        throw new UnreachableException();
        //this.Actor.World.Events.Post(new ItemPrefsDeltaEvent(this.Actor, [.. deltas]));
    }

    private void RemovePreferencesForItemNew(EntityRefId itemId)
    {
        if (!this.PrefsByItem.TryGetValue(itemId, out var prefs))
            return;

        var deltas = prefs.Select(p => (p.Key, EntityRefId.Null, 0));
        this.Actor.World.Events.Post(new ItemPrefsDeltaEventNew(this.World, this.Actor.RefId, [.. deltas]));
    }

    void RemoveFromPrefs(Entity item)
        => this.RemoveFromPrefs(item.RefId);

    void RemoveFromPrefs(EntityRefId itemId)
    {
        if (!this.PrefsByItem.TryGetValue(itemId, out var list))
            return;
        this.PrefsByItem.Remove(itemId);
        foreach (var role in list)
            this.PrefsByRole.Remove(role.Key);
    }

    internal void ClearItem(EntityRefId itemId)
    {
        this.RemoveFromWishlist(itemId);
        this.RemoveFromPrefs(itemId);
    }

    Entity Resolve(EntityRefId id)
        => this.Actor.World.Resolve(id);

    private bool StillValid(Entity i)
    {
        return i.ExistsOn(this.Actor.Map);
    }

    private void UpdateBiases()
    {
        List<EntityRefId> toRemove = [];

        foreach (var (key, bias) in this.ItemBiases)
            if (bias.Tick() == 0)
                toRemove.Add(key);

        foreach (var key in toRemove)
            this.ItemBiases.Remove(key);
    }

    private void UpdateTempIgnore()
    {
        List<EntityRefId> toRemove = [];

        foreach (var (key, cooldown) in this.TempIgnore)
            if (cooldown == 0)
                toRemove.Add(key);
            else
                this.TempIgnore[key] = cooldown - 1;

        foreach (var key in toRemove)
        {
            this.TempIgnore.Remove(key);

            var item = this.Actor.Map.World.Resolve(key);
            if (item.ExistsOn(this.Actor.Map))
            {
                throw new NotImplementedException();
                //this.TryEnqueue(item);
            }
        }
    }

    protected override MapBase Map => this.Actor.Map;
    protected override StaticWorld World => field ??= (StaticWorld)this.Actor.World;

    internal void ApplyPreferenceDelta(ItemRoleKey role, EntityRefId itemId, int score)
    {
        if (this.PrefsByRole.TryGetValue(role, out var existing))
        {
            this.RemoveFromItemsToPrefsNew(existing);

            if (score <= 0)
            {
                this.PrefsByRole.Remove(role);
                this.PrefRemoved?.Invoke(existing);
                this.Notifier.Notify();
                return;
            }
        }
        else if (score <= 0)
            //return;
            throw new InvalidOperationException(
                $"Cannot remove preference for role '{role}' because no preference exists.");
        if (itemId == EntityRefId.Null)
            throw new InvalidCastException(
                $"Tried to assign a preference with a null {nameof(itemId)} for role '{role}' with score '{score}'.");
        var pref = new ItemPrefNew(role, itemId, score);
        this.PrefsByRole[role] = pref;
        if (!this.PrefsByItem.TryGetValue(itemId, out var list))
            this.PrefsByItem[itemId] = list = [];

        list.Add(pref);

        this.PrefUpdated?.Invoke(pref);
        this.Notifier.Notify();
    }

    internal void CommitNew(ItemRoleKey key, EntityRefId itemId, float score)
    {
        EntityRefId oldItemId = EntityRefId.Null;
        if (this.PrefsByRole.TryGetValue(key, out var oldPref))
        {
            oldItemId = oldPref.ItemId;
            var existingList = this.PrefsByItem[oldItemId];
            existingList.RemoveAll(p => p.Key == oldPref.Key);
            if (existingList.Count == 0)
                this.PrefsByItem.Remove(oldItemId);
        }
        if (itemId == EntityRefId.Null)
            return;
        var pref = new ItemPrefNew(key, itemId, score);
        this.PrefsByRole[key] = pref;
        if (!this.PrefsByItem.TryGetValue(itemId, out var list))
            this.PrefsByItem[itemId] = list = [];
        list.Add(pref);
        this.Notifier.Notify();
        this.PreCommitScanCacheNew.Remove(key);
        this.PrefUpdated?.Invoke(pref);
    }

    internal void DiscardPotential(Entity item)
    {
        this.ModifyBias(item, -200);

        foreach (var key in this.PreCommitScanCacheNew.Keys.ToArray())
        {
            if (this.PreCommitScanCacheNew[key].item == item)
                this.PreCommitScanCacheNew.Remove(key);
        }
    }

    [Obsolete]
    internal (ItemRoleDef role, int score) FindBestRole(Entity item)
    {
        throw new NotImplementedException();

        //var allRoles = this.EvaluateWithoutRegistering(item);
        //return allRoles.OrderByDescending(i => i.score).FirstOrDefault();
    }

    internal float GetExistingScore(ItemRoleKey role)
        => this.PrefsByRole.TryGetValue(role, out var pref) ? pref.InventoryScore : 0;

    internal IEnumerable<EquipStatusDecision> GetItemsBySituationalEquipScore(Actor actor, Func<Entity, bool> filter)
    {
        var potential = this.PrefsByItem
                .Select(entry => (item: this.Resolve(entry.Key), scores: entry.Value))
                .Where(e => filter(e.item))
                .Select(e => (e.item, sum: e.scores.Sum(p => p.Key.GetSituationalScore(actor, e.item))));

        foreach (var t in potential.OrderByDescending(a => a.sum))
            yield return new(t.item.RefId, t.sum);
    }

    internal IEnumerable<EquipStatusDecision> GetItemsBySituationalScoreNewNewNew(Actor actor, Func<Entity, bool> filter)
    {
        var potential = this.PrefsByItem
                .Select(entry => (item: this.Resolve(entry.Key), scores: entry.Value))
                .Where(e => filter(e.item))
                .Select(e => (e.item, sum: e.scores.Sum(p => p.Key.GetSituationalEquipScore(actor, e.item))));

        foreach (var t in potential.OrderByDescending(a => a.sum))
            yield return new(t.item.RefId, t.sum);
    }
    internal IEnumerable<(ItemRoleKey role, Entity item, float score)> GetPotentialIntNew()
    {
        if (this.PreCommitScanCacheNew.Count == 0)
            yield break;
        var toRemove = new List<ItemRoleKey>();
        foreach (var (con, (i, score)) in this.PreCommitScanCacheNew)
        {
            if (!StillValid(i))
                toRemove.Add(con);
            else
                yield return (con, i, score);
        }
        // if there's been invalidations, rescan map
        //if (toRemove.Count > 0)
        //{
        //    foreach (var item in this.Actor.Map.Entities)
        //        this.TryEnqueue(item);
        //}
        foreach (var r in toRemove)
            this.PreCommitScanCacheNew.Remove(r);
    }
    internal IEnumerable<(ItemRoleKey role, Entity item, float score)> GetPotentialIntNewByItem()
    {
        if (this.PreCommitScanCacheNew.Count == 0)
            yield break;
        var toRemove = new List<ItemRoleKey>();
        foreach (var (con, (i, score)) in this.PreCommitScanCacheNew)
        {
            if (!StillValid(i))
                toRemove.Add(con);
            else
                yield return (con, i, score);
        }
        // if there's been invalidations, rescan map
        //if (toRemove.Count > 0)
        //{
        //    foreach (var item in this.Actor.Map.Entities)
        //        this.TryEnqueue(item);
        //}
        foreach (var r in toRemove)
            this.PreCommitScanCacheNew.Remove(r);
    }
    // TODO decide how to display multiple roles for one item

    //// TODO decide how to display multiple roles for one item
    internal ItemRoleKey? GetPreferenceNew(Entity item)
    {
        //var pref = this.PrefsInternal.Values.FirstOrDefault(p => p.Item == item);
        var pref = this.PrefsByRole.Values.FirstOrDefault(p => p.ItemId == item.RefId);
        return pref.Key;
        // if itempreferences are struct, then the default returned will have role == null
    }

    internal IEnumerable<Entity> GetWished() => this.WishlistByItem.Keys.Select(this.World.Resolve);

    internal bool InWishlist(Entity item)
        => this.WishlistByItem.ContainsKey(item.RefId);

    internal bool IsIgnored(Entity item)
        => this.TempIgnore.ContainsKey(item.RefId);

    internal bool Keep(Entity item)
        => this.WishlistByItem.ContainsKey(item.RefId) || this.PrefsByItem.ContainsKey(item.RefId);

    internal void TryAddToWishlist(Entity item, ItemEvalNew result)
    {
        if (this.IsIgnored(item))
            return;
        var itemId = item.RefId;
        foreach (var (key, score) in result.Roles)
        {
            if (!this.CompareOnlyWithCommited(key, score))
                continue;

            if (!this.WishlistByRole.TryGetValue(key, out var existing)
                || score > existing.InventoryScore)
            {
                var pref = new ItemPrefNew(key, itemId, score);
                this.WishlistByRole[key] = pref;
                var existingItemId = existing.ItemId;
                if (existingItemId != EntityRefId.Null)
                {
                    var existingList = this.WishlistByItem[existingItemId];
                    existingList.RemoveAll(p => p.Key == key);
                    if (existingList.Count == 0)
                        this.WishlistByItem.Remove(existingItemId);
                }
                if (!this.WishlistByItem.TryGetValue(itemId, out var list))
                    this.WishlistByItem[itemId] = list = [];
                list.Add(pref);
            }
        }
    }

    internal bool TryCommitNew(Entity item)
    {
        if (this.IsIgnored(item))
            return false;

        if (item.World is null)
            throw new InvalidOperationException($"Tried to evaluate disposed item {item}");
        //var results = this.EvaluateAndRegister(item);
        var results = ItemEvaluationSystem.GetOrEvaluateAndRegisterNew(this.Actor, item);
        bool commited = false;
        // commit item for roles where it scores higher than existing items
        foreach (var (Key, Score) in results.Roles)
        {
            if (this.PrefsByRole.TryGetValue(Key, out var existing) && existing.InventoryScore >= Score)
                continue;
            commited = true;
            //this.Commit(Role, item, Score);
            this.Actor.World.Events.Post(new ItemPrefsDeltaEventNew(this.World, this.Actor.RefId, [(Key, item.RefId, Score)]));
        }
        this.RemoveFromWishlist(item);
        return commited;
    }


    internal IEnumerable<(ItemRoleKey role, Entity item, float score)> TryGetPotentialNew()
    {
        foreach (var v in this.GetPotentialIntNew())
            yield return v;
    }



    internal void TryPreCommitNew(Entity item, ItemEvalNew result)
    {
        if (this.IsIgnored(item))
            return;

        foreach (var (key, score) in result.Roles)
            if (this.CompareNew(key, score))
                this.PreCommitScanCacheNew[key] = (item, score);
    }

    //internal override EventHandlerDeclarations WorldEventHandlers => field ??=
    //    new(
    //        new EventRegistration<InventoryItemAddedEvent>(this.OnInventoryItemAdded),
    //        new EventRegistration<EntityDisposedEvent>(this.OnEntityDisposed)
    //    );

    public void ForceDrop(Entity item)
    {
        this.ModifyBias(item, -200);
        this.TempIgnore[item.RefId] = Ticks.FromSeconds(10);
        this.RemovePreferencesForItemNew(item.RefId);
    }

    public IEnumerable<Entity> GetJunk()
    {
        //this.Validate();
        var actor = this.Actor;
        var net = actor.Net;
        var items = actor.Inventory.GetItems();
        foreach (var i in this.ToDiscard.ToArray())
        {
            var item = net.World.Resolve(i);
            if (!items.Contains(item))
            {
                this.RemoveJunk(item);
                continue;
            }
            yield return item;
        }
    }

    public Control GetListControl(Entity entity)
    {
        return new LabelNew(() =>
        {
            //return this.GetPreference(entity);
            return this.GetPreferenceNew(entity)?.ToString() ?? string.Empty;
        })
            .InvalidateOn(this.Notifier);
    }

    public Control GetListControlCount(Entity entity)
    {
        return new LabelNew(() => this.PrefsByItem.GetValueOrDefault(entity.RefId)?.Count.ToString() ?? string.Empty)
        { HoverText = string.Join('\n', this.PrefsByItem.GetValueOrDefault(entity.RefId)?.Select(e => $"{e.Key}:{e.InventoryScore}") ?? []) }
            .InvalidateOn(this.Notifier);
    }

    public Entity GetPreference(Def context)
    {
        return null;
    }

    public float GetTotalSituationalEquipScoreForNew(Entity item)
    {
        if (!this.PrefsByItem.TryGetValue(item.RefId, out var prefs))
            return 0f;

        float total = 0;
        foreach (var pref in prefs)
            total += pref.Key.GetSituationalEquipScore(this.Actor, item);

        return total;
    }

    public float GetTotalSituationalScoreForNew(Entity item)
    {
        if (!this.PrefsByItem.TryGetValue(item.RefId, out var prefs))
            return 0f;

        float total = 0;
        foreach (var pref in prefs)
            total += pref.Key.GetSituationalScore(this.Actor, item);

        return total;
    }

    public IEnumerable<Entity> GetUselessItems(IEnumerable<Entity> entity)
    {
        var items = this.Actor.Inventory.GetItems();
        foreach (var i in items)
            if (!this.IsUseful(i))
                yield return i;
    }

    public bool IsUseful(Entity item)
    {
        if (this.PrefsByItem.ContainsKey(item.RefId))
            return true;
        return false;
    }

    public void ModifyBias(Entity entity, int value)
    {
        if (!this.ItemBiases.TryGetValue(entity.RefId, out var bias))
        {
            bias = new ItemBias(entity, value);
            this.ItemBiases.Add(entity.RefId, bias);
        }
        else
            bias.Value += value;
    }

    public void RemoveJunk(Entity item)
    {
        this.ToDiscard.Remove(item.RefId);
    }

    public void Tick()
    {
        this.UpdateBiases();
        this.UpdateTempIgnore();
    }

    public bool Wants(Entity item)
    {
        if (this.IsIgnored(item))
            return false;

        var result = ItemEvaluationSystem.GetOrEvaluateNew(this.Actor, item);
        foreach (var (role, score) in result.Roles)
        {
            if (this.CompareNew(role, score))
                return true;
        }
        return false;
    }

    public Control Gui => field ??= this.GetGui();

    #region ISaveable implementations
    public ISaveable Load(SaveTag tag)
    {
        return this;
    }

    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        return tag;
    }
    #endregion
    #region ISerializableNew implementations
    public static ItemPreferenceManager Create(IDataReader r) => new ItemPreferenceManager().Read(r);

    public void Write(IDataWriter w)
    {
        w.WriteNewNew(this.PrefsByRole.Values);
    }

    public ItemPreferenceManager Read(IDataReader r)
    {
        var prefs = r.ReadArrayNewNew<ItemPrefNew>();
        this.PrefsByRole = prefs.ToDictionary(p => p.Key);
        this.BuildItemsToPrefsCache();
        return this;
    }
    #endregion
}
