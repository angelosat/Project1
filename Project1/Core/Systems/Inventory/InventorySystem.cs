using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.Systems.Inventory;

[EnsureStaticCtorCall]
internal static class InventorySystem
{
    static InventorySystem()
    {
        Registry.WorldRegister<InventoryAddItemEvent>(OnInventoryAddItem);
        Registry.WorldRegister<InventoryRemoveItemEvent>(OnInventoryRemoveItem);
    }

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
}

internal record struct InventoryItemAddedNewEvent(StaticWorld World, EntityRefId ActorId, EntityRefId ItemId) : IWorldEvent;
//internal record struct InventoryItemAddedNewEvent(EntityRefId ActorId, EntityRefId ItemId) : IEventPayload;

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
