using Project1.Core.Entities;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Towns.Stockpiles;

sealed class StockpileNode : ICollapsibleNode<Def>
{

    readonly Dictionary<Def, StockpileNode> _children = [];
    private List<Entity> _items;
    public Def Key;
    public StockpileNode Parent;
    ChangeNotifier QuantityChanged = new();

    internal IReadOnlyDictionary<Def, StockpileNode> Children => this._children;
    IEnumerable<ICollapsibleNode<Def>> ICollapsibleNode<Def>.Children => this._children.Values;
    public bool IsLeaf => this._children.Count == 0;
    public IReadOnlyList<Entity> Items => _items;
    public string Label { get => this.Key?.LabelReadable ?? field; set => field = value; }
    ICollapsibleNode<Def> ICollapsibleNode<Def>.Parent => Parent;
    public int Quantity
    {
        get => field;
        set
        {
            field = value;
            this.QuantityChanged.Notify();
        }
    }

    public event Action<ICollapsibleNode<Def>> ChildAdded;
    public event Action<ICollapsibleNode<Def>> ChildRemoved;

    public Control GetControl()
        => new LabelNew(() => $"{this.Label} {this.Quantity}").InvalidateOn(this.QuantityChanged);

    internal void AddItem(Entity item)
    {
        // lazy allocation: only leaves actually use this
        (this._items ??= []).Add(item);
    }
    internal StockpileNode GetOrCreate(Def key, out bool created)
    {
        created = false;
        if (!this._children.TryGetValue(key, out var node))
        {
            node = new StockpileNode { Key = key, Parent = this };
            this._children[key] = node;
            this.ChildAdded?.Invoke(node);
            created = true;
        }
        return node;
    }
    internal void RemoveItem(Entity item)
    {
        this._items?.Remove(item);
    }
    internal void RemoveNode(Def def)
    {
        if (!this._children.Remove(def, out var node))
        {
            throw new InvalidOperationException($"Attempted to remove non-existent child: {def}");
        }
        //this._children.Remove(def, out var node);
        this.ChildRemoved?.Invoke(node);
    }
}
sealed class StockpileTracker
{
    readonly Dictionary<Entity, StockpileNode> _itemToLeaf = [];
    private readonly List<GroupSelector> _levels;
    private readonly StockpileNode _root = new();
    internal Dictionary<Type, StockpileTracker> Trackers = [];

    public StockpileTracker(string label, params GroupSelector[] levels)
    {
        this._root.Label = label;
        this._levels = [.. levels];
    }

    public IEnumerable<Entity> Items => this._itemToLeaf.Keys;
    internal StockpileNode Root => this._root;

    event Action<StockpileNode> NodeAdded;
    event Action<(IEnumerable<StockpileNode> added, IEnumerable<StockpileNode> removed)> NodesUpdated;

    public void Add(Entity item)
    {
        int qty = item.StackSize;

        var node = _root;
        node.Quantity += qty;

        foreach (var level in _levels)
        {
            var key = level(item);
            node = node.GetOrCreate(key, out var created);
            if (created)
                this.NodesUpdated?.Invoke(([node], []));
            node.Quantity += qty;
        }

        node.AddItem(item); // only matters at leaf
        this._itemToLeaf[item] = node;
    }
    public IEnumerable<Entity> GetItems(Def firstKey, params Def[] path)
    {
        var node = this._root;

        foreach (var key in path.Prepend(firstKey))
        {
            if (!node.Children.TryGetValue(key, out node))
                return [];
        }

        return node.Items ?? Enumerable.Empty<Entity>();
    }
    public int Count(Def firstKey, params Def[] path)
    {
        var node = this._root;

        foreach (var key in path.Prepend(firstKey))
        {
            if (!node.Children.TryGetValue(key, out node))
                return 0;
        }

        return node.Items?.Count ?? 0;
    }
    public void Remove(Entity item)
    {
        if (!_itemToLeaf.TryGetValue(item, out var leaf))
            return;

        int qty = item.StackSize;

        // remove from leaf storage
        leaf.RemoveItem(item);
        this._itemToLeaf.Remove(item);

        var node = leaf;

        while (node != null)
        {
            node.Quantity -= qty;

            var parent = node.Parent;

            // stop at root (never remove root)
            if (parent == null)
                break;

            // prune if empty
            if (node.Quantity == 0 && node.Children.Count == 0)
            {
                parent.RemoveNode(node.Key);
                this.NodesUpdated?.Invoke(([], [node]));
            }

            node = parent;
        }
    }

    internal bool Update(Entity item, int previousStackSize)
    {
        if (!this._itemToLeaf.TryGetValue(item, out var leaf))
            return false;
        var oldQuantity = previousStackSize;
        var newQuantity = item.StackSize;
        var qty = newQuantity - oldQuantity;
        var node = leaf;
        while (node != null)
        {
            node.Quantity += qty;
            node = node.Parent;
        }
        return true;
    }
}
sealed class StockpileTrackerManager
{
    internal Dictionary<Type, StockpileTracker> Trackers = [];

    public StockpileTrackerManager(params (string label, Type defType, GroupSelector[] selectors)[] args)
    {
        foreach (var arg in args)
        {
            this.Trackers.Add(arg.defType, new(arg.label, arg.selectors));
        }
    }

    internal bool Add(Entity item)
    {
        //this.Trackers[item.Profile?.GetType() ?? typeof(Def)].Add(item);
        if (!this.Trackers.TryGetValue(GetKey(item), out var tracker))
            return false;
        tracker.Add(item);
        return true;
    }
    internal IEnumerable<Entity> Get<T>() where T : Def
        => this.Trackers[typeof(T) ?? typeof(Def)].Items;
    internal IEnumerable<Entity> Get(Def def)
        => this.Trackers[def.GetType()].Items;

    internal Control GetControl()
    {
        var list = new ListCollapsible<Def>();
        var nodes = this.Trackers.Values;
        list.Build(nodes.Select(n => n.Root));
        return list;
    }
    internal IEnumerable<Entity> GetItems(Def firstKey, params Def[] path)
    => this.Trackers.TryGetValue(firstKey.GetType(), out var tracker)
        ? tracker.GetItems(firstKey, path)
        : [];
    internal int Count(Def firstKey, params Def[] path)
   => this.Trackers.TryGetValue(firstKey.GetType(), out var tracker)
       ? tracker.Count(firstKey, path)
       : 0;

    internal bool Remove(Entity item)
    {
        if (!this.Trackers.TryGetValue(GetKey(item), out var tracker))
            return false;
        tracker.Remove(item);
        return true;
    }
    internal bool Update(Entity item, int previousStackSize)
    {
        if (!this.Trackers.TryGetValue(GetKey(item), out var tracker))
            return false;
        tracker.Update(item, previousStackSize);
        return true;
    }

    private static Type GetKey(Entity item)
        => item.Profile?.GetType() ?? typeof(Def);
}

delegate Def GroupSelector(Entity item);
