using Microsoft.Xna.Framework;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Inventory;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core.Entities;

interface IUpdatable
{
    IDisposable Subscribe(Action handler);
}

public class GameObjectSlot : ITooltippable, IUpdatable, ISaveableFinal
{
    Func<GameObject, bool> _Filter = o => true;
    GameObject _parent;
    readonly Signal _updated = new();
    public Container ContainerNew;
    public Func<Icon> GetIcon;
    public string Name = string.Empty;
    public EntityRefId? PendingRefId;

    public GameObjectSlot(byte id)
    {
        this.ID = id;
    }
    public GameObjectSlot(Entity obj = null, int stackSize = 1)
    {
        Object = obj;
        StackSize = obj == null ? 0 : stackSize;
    }
    public GameObjectSlot(ItemContainer parent, Entity obj = null, int stackSize = 1)
    {
        this.Container = parent;
        Object = obj;
        StackSize = obj == null ? 0 : stackSize;
    }

    public ItemContainer Container { get; set; }
    static public GameObjectSlot Empty
    {
        get { return new GameObjectSlot(); }
    }
    public Func<GameObject, bool> Filter
    {
        get { return this.ContainerNew == null ? this._Filter : this.ContainerNew.Filter; }
        set { this._Filter = value; }
    }
    public bool HasValue => this.Object != null;
    public int ID { get; set; } = -1;
    public string LabelReadable => this.Object?.LabelReadable ?? string.Empty;
    public Entity Link { get; set; }
    /// <summary>
    /// If the object is in another container, setting the slot will remove it from the other container.
    /// </summary>
    public virtual Entity? Object
    {
        get => this.Link ?? field;
        private set
        {
            field = value;
            this._updated.Raise();
        }
    }
    public GameObject Owner
    {
        get => this.Container == null ? this._parent : this.Container.Parent;
        set
        {
            this._parent = value;
            if (this.HasValue)
                this.Object.Parent = value;
        }
    }
    public int StackMax => this.Object is null ? 1 : Object.StackMax;
    public int StackSize
    {
        get { return this.HasValue ? this.Object.StackSize : 0; }
        set
        {
            if (value == 0)
            {
                this.Object = null;
                return;
            }
            if (this.HasValue)
            {
                throw new NotImplementedException();
                //this.Object.StackSize = value;
            }
        }
    }
    public Color? TooltipColor => this.Object?.TooltipColor;

    public void Assign(EntityRefId refId)
    {
        var item = this.Owner.World.Resolve(refId);
        var prevItem = this.Object;
        if (prevItem is not null)
        {
            prevItem.Slot = null;
            prevItem.Parent = null;
        }
        if (item is not null)
        {
            //item.Detach();
            EntitySystem.Detach(item);
            item.Slot = this;
            item.Parent = this.Owner;
            item.Transform.Anchor = this.Owner;
        }
        this.Object = item;
        //if (item != prevItem)
        //{
        //    this.Owner.World.Events.Post(new SlotUpdatedNewEvent(this, item, prevItem));
        //    //this.Owner.World.Events.Post(new SlotUpdatedNewEvent(this));
        //}
    }
    public bool Assign(Entity newItem, out Entity prevItem)
    {
        prevItem = this.Object;
        if (newItem is not null && !this.Filter(newItem))
            return false;
        if (prevItem is not null)
        {
            prevItem.Slot = null;
            prevItem.Parent = null;
        }
        this.Object = newItem;
        this.OnObjectChanged();
        if (newItem is not null)
        {
            var prevSlot = newItem.Slot;
            EntitySystem.Detach(newItem);
            prevSlot?.Object = prevItem;
            newItem.Slot = this;
            //newItem.Transform.Anchor = this.Owner;
            newItem.Parent = this.Owner;
        }
        //this.Owner.World.Events.Post(new SlotUpdatedNewEvent(this));
        return true;
    }
    /// <summary>
    /// Sets Object to null and returns true if Object was non-null.
    /// </summary>
    /// <returns></returns>
    public bool Clear()
    {
        bool had = HasValue;
        Object = null;
        StackSize = 0; // WARNING! i had this commented out for some reason
        this.Link = null;
        return had;
    }
    public void Save(SaveTag tag)
    {
        //tag.Save("Index", this.ID);
        tag.Save("Content", this.Object.RefId);
    }
    public void Load(SaveTag tag)
    {
        this.PendingRefId = tag.LoadEntityRefId("Content");
    }
    //public List<SaveTag> Save()
    //{
    //    List<SaveTag> data = [new SaveTag(SaveTag.Types.Compound, "Object", Object.Save())];
    //    return data;
    //}
    //static public GameObjectSlot Create(SaveTag tag)
    //{
    //    return Create(null, tag);
    //}
    //static public GameObjectSlot Create(ItemContainer parent, SaveTag tag)
    //{
    //    throw new UnreachableException(); // TODO should load the refid instead of the actual entity
    //    var obj = (SaveTag.Types)tag["Object"].Type switch
    //    {
    //        SaveTag.Types.Compound => (Entity)GameObject.Load((SaveTag)tag["Object"]),//, world),
    //        _ => throw new ArgumentException("Invalid tag type"),
    //    };
    //    GameObjectSlot slot = new GameObjectSlot(parent, obj);
    //    return slot;
    //}
    //public GameObject Load(SaveTag tag)
    //{
    //    throw new UnreachableException(); // TODO should load the refid instead of the actual entity
    //    GameObject obj = (SaveTag.Types)tag["Object"].Type switch
    //    {
    //        SaveTag.Types.Compound => (Entity)GameObject.Load((SaveTag)tag["Object"]),//, world),
    //        _ => throw new ArgumentException("Invalid tag type"),
    //    };
    //    this.Object = obj;
    //    return obj;
    //}
    public GameObjectSlot Clone()
    {
        // maybe return new object?
        return new GameObjectSlot(Object, StackSize) { Filter = this.Filter, Container = this.Container, Owner = this.Owner };
    }
    /// <summary>
    /// Copies the object and stack amount of one slot to another, and returns the old values of the target slot.
    /// </summary>
    /// <param name="source"></param>
    /// <param name="target"></param>
    /// <returns></returns>
    static public GameObjectSlot Copy(GameObjectSlot source, GameObjectSlot target)
    {
        GameObjectSlot temp = target.Clone();
        target.Object = source.Object;
        target.StackSize = source.StackSize;
        return temp;
    }
    public IEnumerable<Control> GetTooltipControls()
    {
        //yield break;
        //if (Object is not null)
        //{
        //    //this.Object.GetTooltipInfo(tooltip);
        //    foreach (var ctrl in this.Object.GetTooltipControls())
        //        yield return ctrl;
        //}
        if (this.ContainerNew is not null)
            yield return new LabelNew(this.ContainerNew.ToString());
        yield return new Label(this.ToString());
    }
    public ITooltippable GetTooltipTarget() => this.Object;
    public void Read(IDataReader r)
    {
        this.ID = r.ReadInt32();
        this.Name = r.ReadString();
        if (!r.ReadBoolean()) // if not having a value
            return;
        this.PendingRefId = r.ReadEntityRefId();
        //// set backing field instead of property so inventorychanged event isn't raised
        //this._object = GameObject.Create(r);
        //this._object.Parent = this.Owner;
        //this._object.Slot = this;
        //// no need to set stacksize here since it's saved along with the object
        //// PLUS i don't want to raise inventorychanged event that's raised in the property setter
    }
    public IDisposable Subscribe(Action h) => this._updated.Subscribe(h);
    public bool Swap(GameObjectSlot otherSlot)
    {
        var otherobj = otherSlot.Object;
        otherSlot.Object = this.Object;
        this.Object = otherobj;
        return true;
    }
    public override string ToString()
    {
        return $"{this.ID}: {(!string.IsNullOrWhiteSpace(this.Name) ? this.Name + ":" : string.Empty)} {(Object is not null ? Object.Name + $" ({StackSize})" : "<empty>")}";
    }
    public void Write(IDataWriter w)
    {
        w.Write(this.ID);
        w.Write(this.Name);
        w.Write(this.HasValue);
        if (this.HasValue)
            w.Write(this.Object.RefId);
        //    this.Object.Write(writer);
    }

    internal void Consume(int amount)
    {
        if (this.Object is null)
            return;
        if (this.Object.StackSize > amount)
            //this.Object.Consume(amount);
            EntitySystem.ApplyStackDelta(this.Object, -amount);
        else
        {
            this.Object.Net.DisposeObject(this.Object);
            this.Clear();
        }
    }
    internal void Resolve(StaticWorld world)
    {
        if (!this.PendingRefId.HasValue)
            return;
        var item = world.Resolve(this.PendingRefId.Value);
        item.Parent = this.Owner;
        item.Transform.Anchor = this.Owner;
        item.Slot = this;
        this.Object = item;
        this.PendingRefId = null;
    }

    void OnObjectChanged()
    {
        this.GetIcon = () => Object.GetIcon();
    }
}
