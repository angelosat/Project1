using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.Systems.Inventory;

[EnsureStaticCtorCall]
internal static class InventorySystem
{
    static InventorySystem()
    {
        //yield return ("Gear", typeof(InventoryUI));
        Registry.RegisterActorTab("Gear", typeof(InventoryUI));
        //Registry.WorldRegister<ActorCarriedItemEvent>(OnActorCarryingItem);
        Registry.WorldRegister<InventoryAddItemEvent>(OnInventoryAddItem);
        Registry.WorldRegister<InventoryRemoveItemEvent>(OnInventoryRemoveItem);
        Registry.Register<SlotUpdatingEvent>(OnSlotUpdatingEvent);
    }

    private static void OnSlotUpdatingEvent(SlotUpdatingEvent e)
    {
        var world = e.World;
        var owner = world.Resolve(e.OwnerId);
        var slot = owner.GetSlot(e.SlotIndex);
        var oldContent = slot.Object;
        var newContent = world.Resolve(e.NewContentId);
        slot.Assign(e.NewContentId);
        if (oldContent != newContent)
            world.Events.Post(new SlotUpdatedNewEvent(slot, newContent, oldContent));
    }

    internal static void SlotAssign(GameObjectSlot slot, Entity item)
        => item.World.Events.Post(new SlotUpdatingEvent((StaticWorld)item.World, slot.Owner.RefId, slot.ID, item.RefId));

    private static void OnInventoryAddItem(InventoryAddItemEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var item = e.World.Resolve(e.ItemId);
        var container = actor.Inventory.Contents;
        container.DetachAndAddInternal(item);
        actor.World.Events.Post(new InventoryItemAddedNewEvent((StaticWorld)actor.World, actor.RefId, item.RefId));
    }

    private static void OnInventoryRemoveItem(InventoryRemoveItemEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var item = e.World.Resolve(e.ItemId);
        var container = actor.Inventory.Contents;
        container.RemoveInternal(item);
    }
    //{
    //    var actor = e.World.Resolve<Actor>(e.ActorId);
    //    var item = e.World.Resolve(e.ItemId);
    //    var container = actor.Inventory.Contents;
    //    if (item.Container == container)
    //        throw new Exception();
    //    if (container.FirstOrDefault(i => i.CanAbsorb(item)) is Entity existing)
    //    {
    //        if (item.StackSize > existing.StackAvailableSpace)
    //            throw new NotImplementedException();
    //        var amount = item.StackSize;
    //        existing.Add(amount);
    //        item.Consume(amount);
    //        item.World?.Events.Post(new InventoryItemMergedEvent(actor, existing, amount));
    //        destinationStack = existing;
    //        return;
    //    }

    //    if (item.World is null)
    //        actor.World?.Register(item);

    //    container.AddInt(item);


    //    actor.World?.Events.Post(new InventoryItemAddedEvent(actor, item));
    //    destinationStack = item;
    //}

    internal static void Carry(Actor actor, Entity source, int amount)
    {
        Entity finalItem;
        if (source == actor.Hauled)
            throw new Exception();

        if (!source.IsHaulable)
            throw new Exception();
        if (amount == 0)
            throw new Exception("Amount must be specified");
        if (amount < 0)
            amount = source.StackSize;
        if (amount > source.StackSize)
            throw new Exception("Cannot take more than stack size");
        if (amount < source.StackSize)
        {
            finalItem = source.Split(amount); // this creates a new entity
            // TODO: dont create a new entity when extracting from the target stack to merge with the currently carried stack
        }
        else
            finalItem = source;

        // if currently hauling something else, it must be made sure that it's of the same type so we can increase its stacksize. otherwise there has been a bug earlier
        if (actor.Inventory.HaulSlot.Object is not GameObject existing)
        {
            //actor.Inventory.HaulSlot.Assign(finalItem, out var _);
            SlotAssign(actor.Inventory.HaulSlot, finalItem);
            actor.World.Events.Post(new ActorCarriedNewItemEvent(actor, finalItem, source));
            //actor.Map.Events.Post(new ActorHaulingNewItemEvent(actor, target));
            //actor.World.Events.Post(new ActorCarriedItemEvent((StaticWorld)actor.World, actor.RefId, target.RefId));
            return;
        }

        if (!existing.CanAbsorb(finalItem))
            throw new Exception();

        // if the amount specified to haul will make the existing hauled item exceed the stackmax, there's been a bug
        if (existing.StackSize + amount > existing.StackMax)
            throw new Exception();

        EntitySystem.TransferStack(finalItem, (Entity)existing, amount);
        //actor.Map.Events.Post(new ActorHaulingNewItemEvent(actor, target));
        //actor.World.Events.Post(new ItemCarriedEvent((StaticWorld)actor.World, actor.RefId));
    }

    internal static void Give(Actor actor, Entity item, out Entity destinationStack)
    {
        var container = actor.Inventory.Contents;
        if (item.Container == container)
            throw new Exception();
        if (container.FirstOrDefault(i => i.CanAbsorb(item)) is Entity existing)
        {
            if (item.StackSize > existing.StackAvailableSpace)
                throw new NotImplementedException();
            var amount = item.StackSize;
            //existing.Add(amount);
            //item.Consume(amount);
            EntitySystem.TransferStack(item, existing, amount);
            item.World?.Events.Post(new InventoryItemMergedEvent(actor, existing, amount));
            destinationStack = existing;
            return;
        }

        if (item.World is null)
            //throw new Exception();
            //actor.World?.Register(item);
            EntitySystem.Register(item, actor.World);

        //container.AddInt(item);
        actor.World?.Events.Post(new InventoryAddItemEvent((StaticWorld)actor.World, actor.RefId, item.RefId));
        //actor.World?.Events.Post(new InventoryItemAddedEvent(actor, item));
        destinationStack = item;
    }

    extension(Entity actor)
    {
        public InventoryComp Inventory => actor.GetComponent<InventoryComp>();
        public Entity Hauled => actor.Inventory.HaulSlot.Object;
        public bool IsHauling => actor.Hauled is not null;
    }
}

internal record struct InventoryItemAddedNewEvent(StaticWorld World, EntityRefId ActorId, EntityRefId ItemId) : IWorldEvent;

internal record struct ActorCarriedNewItemEvent(Actor Actor, Entity Current, Entity Source) : IEventPayload;
//[NetworkReplicate]
internal record struct ActorCarriedItemEvent(StaticWorld World, EntityRefId ActorId, EntityRefId ItemId)
    : IWorldEvent, ISerializableNewNew<ActorCarriedItemEvent>
{
    public static ActorCarriedItemEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            ItemId = r.ReadEntityRefId()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.ItemId);
}
//internal record struct InventoryItemAddedNewEvent(EntityRefId ActorId, EntityRefId ItemId) : IEventPayload;

[NetworkReplicate]
internal record struct ActorPickingUpItemEvent(StaticWorld World, EntityRefId ActorId, EntityRefId ItemId)
    : IWorldEvent, ISerializableNewNew<ActorPickingUpItemEvent>
{
    public static ActorPickingUpItemEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            ItemId = r.ReadEntityRefId()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.ItemId);
}

[NetworkReplicate]
internal record struct InventoryAddItemEvent(StaticWorld World, EntityRefId ActorId, EntityRefId ItemId)
    : IWorldEvent, ISerializableNewNew<InventoryAddItemEvent>
{
    public static InventoryAddItemEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            ItemId = r.ReadEntityRefId()
        };

    public IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.ItemId);
}

[NetworkReplicate]
internal record struct InventoryRemoveItemEvent(StaticWorld World, EntityRefId ActorId, EntityRefId ItemId)
    : IWorldEvent, ISerializableNewNew<InventoryRemoveItemEvent>
{
    public static InventoryRemoveItemEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            ItemId = r.ReadEntityRefId()
        };

    public IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.ItemId);
}
