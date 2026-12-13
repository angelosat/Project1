using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Input;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Inventory;

public sealed class ContainerList : Inspectable, IEnumerable<Entity>, ISerializableNew<ContainerList>, ISaveable
{
    TableObservable<Entity> _gui;

    readonly List<Entity> Contents = [];
    readonly List<EntityRefId> ContentsIds = [];

    public Entity Parent;

    public event Action<Entity> ItemAdded, ItemRemoved;

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)this.Contents).GetEnumerator();
    }

    internal void Add(IEnumerable<Entity> items)
    {
        foreach (var item in items)
            this.Add(item);
    }

    internal void DetachAndAddInternal(Entity item)
    {
        //item.DetachInternal();
        EntitySystem.Detach(item);
        this.Contents.Add(item);
        item.Container = this;
        item.Parent = this.Parent;
        this.ItemAdded?.Invoke(item);
    }

    internal void AddInternal(Entity item)
    {
        this.Contents.Add(item);
        item.Container = this;
        item.Parent = this.Parent;
        this.ItemAdded?.Invoke(item);
    }

    internal IEnumerable<Entity> GetContents()
    {
        foreach (var i in this.Contents)
            yield return i;
    }

    internal void RemoveInternal(Entity item)
    {
        if (item.Container != this)
            throw new Exception();

        if (!this.Contents.Remove(item))
            throw new InvalidOperationException("Item container reference is inconsistent with its contents.");

        item.Container = null;
        item.Parent = null;

        this.ItemRemoved?.Invoke(item);
    }

    public void Add(Entity item)
    {
        this.Add(item, out _);
    }

    public void Add(Entity item, out Entity destinationStack)
    {
        if (item.Container == this)
            throw new Exception();

        if (this.Contents.FirstOrDefault(i => i.CanAbsorb(item)) is Entity existing)
        {
            if (item.StackSize > existing.StackAvailableSpace)
                throw new NotImplementedException();
            var amount = item.StackSize;
            //existing.Add(amount);
            //item.Consume(amount);
            EntitySystem.TransferStack(item, existing, amount);
            item.World?.Events.Post(new InventoryItemMergedEvent(this.Parent as Actor, existing, amount));
            destinationStack = existing;
            return;
        }

        if (item.World is null)
            //this.Parent.World?.Register(item);
        EntitySystem.Register(item, this.Parent.World);

        //item.Detach();
        EntitySystem.Detach(item);

        ((ICollection<Entity>)this.Contents).Add(item);
        item.Container = this;
        item.Parent = this.Parent;

        this.Parent.World?.Events.Post(new InventoryItemAddedEvent(this.Parent as Actor, item));
        this.ItemAdded?.Invoke(item);
        destinationStack = item;
    }

    public bool Contains(Entity item)
    {
        return ((ICollection<Entity>)this.Contents).Contains(item);
    }

    public override IEnumerable<(string item, object value)> Inspect()
    {
        yield return (nameof(this.Parent), this.Parent);
        yield return (nameof(this.Contents), this.Contents);
    }

    public bool Remove(Entity item)
    {
        if (item.Container != this)
            throw new Exception();

        if (!((ICollection<Entity>)this.Contents).Remove(item))
            throw new InvalidOperationException("Item container reference is inconsistent with its contents.");

        item.Container = null;
        item.Parent = null;

        this.ItemRemoved?.Invoke(item);
        item.World.Events.Post(new InventoryItemRemovedEvent(this.Parent as Actor, item));

        return true;
    }

    public int Count => this.Contents.Count;

    public Control Gui
    {
        get
        {
            var actor = this.Parent as Actor;
            _gui ??= new TableObservable<Entity>()
                    //.AddColumn("name", 96, o => new Label(() => o.Name, () => Inspector.Refresh(o)) { TooltipFunc = o.GetInventoryTooltip })
                    .AddColumn("name", 96, o => new Label(() => o.Name, () => Inspector.Refresh(o)) { TooltipTargetFunc = () => o })
                    .AddColumn("preference", 96, o => actor.ItemPreferences.GetListControl(o))
                    .AddColumn("weight", 32, o => new Label(() => o.TotalWeight.ToString("0.# kg")))
                    .AddColumn("drop", Icon.Cross.Width, o => IconButton.CreateSmall(Icon.Cross, () => drop(o), "Drop").ShowOnParentFocus(true));

            throw new Exception();
            return null;// _gui.Bind(this.Contents);
            void drop(Entity o)
            {
                if (actor.IsSpawned && actor.IsTownMember)
                    Ingame.Instance.Events.Post(new PlayerForcedDropInventoryItemEvent(this.Parent, o, o.StackSize));
            }
        }
    }

    public override string LabelReadable => this.ToString();

    #region IEnumerable implementations
    public IEnumerator<Entity> GetEnumerator()
    {
        return ((IEnumerable<Entity>)this.Contents).GetEnumerator();
    }
    #endregion
    #region ISaveable implementations
    public SaveTag Save(string name = "")
    {
        var save = new SaveTag(SaveTag.Types.Compound, name);
        save.Save("Contents", this.Contents.Select(e => e.RefId).ToList());
        return save;
    }
    public ISaveable Load(SaveTag tag)
    {
        if (tag.TryLoadListInt("Contents", out var list))
        {
            var items = this.Parent.World.Resolve(list);
            foreach (var i in items)
            {
                this.Contents.Add(i);
                i.Container = this;
            }
        }

        return this;
    }
    #endregion
    #region ISerializableNew implementations
    public void Write(IDataWriter w)
    {
        w.Write(this.Contents.Count);
        foreach (var o in this.Contents)
            w.Write(o.RefId);
    }
    public ContainerList Read(IDataReader r)
    {
        var count = r.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            var id = r.ReadEntityRefId();
            //var obj = this.Parent.World.Resolve<Entity>(id);
            //this.Contents.Add(obj);
            //obj.Container = this;
            this.ContentsIds.Add(id);
        }
        return this;
    }

    public static ContainerList Create(IDataReader r) => new ContainerList().Read(r);

    internal void ResolveItems(WorldBase world)
    {
        foreach (var id in this.ContentsIds)
        {
            var entity = world.Resolve(id);
            this.Contents.Add(entity);
            entity.Container = this;
        }
        this.ContentsIds.Clear();
    }
    #endregion
}
