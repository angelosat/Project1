using Microsoft.Xna.Framework;
using Project1.Core.Helpers;
using Project1.Core.Networking.Packets;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Inventory;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Project1.Core.Entities;

interface IUpdatable
{
    IDisposable Subscribe(Action handler);
}
public class GameObjectSlot : ITooltippable, IUpdatable
{
    readonly Signal _updated = new();
    public IDisposable Subscribe(Action h) => this._updated.Subscribe(h);
    Func<GameObject, bool> _Filter = o => true;
    public Func<GameObject, bool> Filter
    {
        get { return this.ContainerNew == null ? this._Filter : this.ContainerNew.Filter; }
        set { this._Filter = value; }
    }
    public Action<GameObject> ObjectChangedAction = o => { };
    public string Name = "";
    public ItemContainer Container { get; set; }
    public Container ContainerNew;
    public EntityRefId? PendingRefId;
    GameObject _parent;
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
    public int ID { get; set; } = -1;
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
    public int StackMax => this.Object is null ? 1 : Object.StackMax;
    GameObject _link;
    public GameObject Link
    {
        get { return this._link; }
        set
        {
            var old = this._link;
            this._link = value;
            if (old != this._link)
                ObjectChangedAction(this._link);
        }
    }
    GameObject _object;

    /// <summary>
    /// If the object is in another container, setting the slot will remove it from the other container.
    /// </summary>
    public virtual GameObject Object
    {
        get => this.Link ?? _object;
        private set
        {
            this._object = value;
            this._updated.Raise();
        }
    }
    public bool HasValue => this.Object != null;
    public Func<Icon> GetIcon;

    public GameObjectSlot(byte id)
    {
        this.ID = id;
    }
    public GameObjectSlot(GameObject obj = null, int stackSize = 1)
    {
        Object = obj;
        StackSize = obj == null ? 0 : stackSize;
    }
    public GameObjectSlot(ItemContainer parent, GameObject obj = null, int stackSize = 1)
    {
        this.Container = parent;
        Object = obj;
        StackSize = obj == null ? 0 : stackSize;
    }

    void OnObjectChanged()
    {
        this.GetIcon = () => Object.GetIcon();
    }

    public bool Swap(GameObjectSlot otherSlot)
    {
        var otherobj = otherSlot.Object;
        otherSlot.Object = this.Object;
        this.Object = otherobj;
        return true;
    }
    static public bool Swap(GameObjectSlot slot1, GameObjectSlot slot2)
    {
        return slot1.Swap(slot2);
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

    public GameObjectSlot SetObject(GameObject obj)
    {
        this.Object = obj;
        return this;
    }
    public void Assign(EntityRefId refId)
    {
        var item = this.Owner.World.Resolve(refId);
        var prevItem = this.Object;
        if (item is not null)
        {
            //item.Detach();
            EntitySystem.Detach(item);
            item.Parent = this.Owner;
            item.Transform.Anchor = this.Owner;
        }
        this.Object = item;
        if (item != prevItem)
        {
            this.Owner.World.Events.Post(new SlotUpdatedEvent(this));
            //this.Owner.World.Events.Post(new SlotUpdatedNewEvent(this));
        }
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="newItem"></param>
    /// <returns>The previous item (or null) the slot held.</returns>
    public bool Assign(GameObject newItem, out GameObject prevItem)
    {
        prevItem = this._object;
        if (newItem is not null && !this.Filter(newItem))
            return false;
        if (prevItem is not null)
        {
            prevItem.Slot = null;
            prevItem.Parent = null;
        }
        this.Object = newItem;
        this.ObjectChangedAction(newItem);
        this.OnObjectChanged();
        if (newItem is not null)
        {
            //newItem.Container?.Remove(newItem as Entity);
            //newItem.Map?.Despawn(newItem as Entity);
            //newItem.Slot?.Object = prevItem;
            //newItem.Slot = this;
            //newItem.Owner = this.Owner;

            var prevSlot = newItem.Slot;
            //((Entity)newItem).Detach();
            EntitySystem.Detach((Entity)newItem);
            prevSlot?.Object = prevItem;
            newItem.Slot = this;
            newItem.Transform.Anchor = this.Owner;
        }
        this.Owner.World.Events.Post(new SlotUpdatedEvent(this));
        return true;
    }
    public bool AssignAndSync(GameObject newItem, out GameObject prevItem)
    {
        if (this.Owner.Net.IsClient)
        {
            prevItem = null;
            return false;
        }
        var result = this.Assign(newItem, out prevItem);
        PacketSlotAssign.Send(this.Owner as Entity, this.ID, newItem as Entity);
        return result;
    }
    public bool Assign(GameObject newItem)
    {
        return this.Assign(newItem, out _);
    }
    public override string ToString()
    {
        return $"{this.ID}: {(!string.IsNullOrWhiteSpace(this.Name) ? this.Name + ":" : "")} {(Object is not null ? Object.Name + $" ({StackSize})" : "<empty>")}";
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

    public List<SaveTag> Save()
    {
        List<SaveTag> data = [new SaveTag(SaveTag.Types.Compound, "Object", Object.Save())];
        return data;
    }

    static public GameObjectSlot Create(SaveTag tag)
    {
        return Create(null, tag);
    }
    static public GameObjectSlot Create(ItemContainer parent, SaveTag tag)
    {
        throw new UnreachableException(); // TODO should load the refid instead of the actual entity
        GameObject obj = (SaveTag.Types)tag["Object"].Type switch
        {
            SaveTag.Types.Compound => GameObject.Load((SaveTag)tag["Object"]),//, world),
            _ => throw new ArgumentException("Invalid tag type"),
        };
        GameObjectSlot slot = new GameObjectSlot(parent, obj);

        return slot;
    }
    public GameObject Load(SaveTag tag)
    {
        throw new UnreachableException(); // TODO should load the refid instead of the actual entity
        GameObject obj = (SaveTag.Types)tag["Object"].Type switch
        {
            SaveTag.Types.Compound => GameObject.Load((SaveTag)tag["Object"]),//, world),
            _ => throw new ArgumentException("Invalid tag type"),
        };
        this.Object = obj;
        return obj;
    }



    public GameObjectSlot Clone()
    {
        // maybe return new object?
        return new GameObjectSlot(Object, StackSize) { Filter = this.Filter, Container = this.Container, Owner = this.Owner };
    }

    static public GameObjectSlot Empty
    {
        get { return new GameObjectSlot(); }
    }

    public string LabelReadable => this.Object?.LabelReadable ?? "";

    public Color? TooltipColor => this.Object?.TooltipColor;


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
    internal void Consume(int amount)
    {
        if (this.Object is null)
            return;
        if (this.Object.StackSize > amount)
            //this.Object.Consume(amount);
            EntitySystem.ApplyStackDelta((Entity)this.Object, -amount);
        else
        {
            this.Object.Net.DisposeObject(this.Object as Entity);
            this.Clear();
        }
    }
    public ITooltippable GetTooltipTarget() => this.Object;
    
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

    internal void Resolve(StaticWorld world)
    {
        if (!this.PendingRefId.HasValue)
            return;
        var item = world.Resolve(this.PendingRefId.Value);
        item.Parent = this.Owner;
        item.Transform.Anchor = this.Owner;
        item.Slot = this;
        this._object = item;
        this.PendingRefId = null;
    }
}
