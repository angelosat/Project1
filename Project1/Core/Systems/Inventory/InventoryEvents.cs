using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Events;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.Inventory;

internal record struct SlotUpdatedNewEvent(GameObjectSlot Slot, Entity NewContent, Entity OldContent) : IEventPayload;

[NetworkReplicate]
internal record struct SlotUpdatingEvent(StaticWorld World, EntityRefId OwnerId, SlotIndex SlotIndex, EntityRefId NewContentId) 
    : IWorldEvent, ISerializableNewNew<SlotUpdatingEvent>
{
    //public readonly SlotIndex SlotIndex;
    //public readonly EntityRefId Owner;
    //public readonly EntityRefId Content;
    //public readonly GameObjectSlot Slot;
    //public SlotUpdatedEvent(GameObjectSlot slot)
    //{
    //    this.Slot = slot;
    //    this.SlotIndex = slot.ID;
    //    this.Owner = slot.Owner.RefId;
    //    this.Content = slot.Object?.RefId ?? EntityRefId.Null;
    //}
    //public SlotUpdatedEvent(SlotIndex slotIndex, EntityRefId ownerRefId, EntityRefId contentRefId)
    //{
    //    this.SlotIndex = slotIndex;
    //    this.Owner = ownerRefId;
    //    this.Content = contentRefId;
    //}

    public static SlotUpdatingEvent Create(IDataReader r)
        => new()
        {
            OwnerId = r.ReadEntityRefId(),
            SlotIndex = new SlotIndex(r.ReadInt32()),
            NewContentId = r.ReadEntityRefId()
        };

    public IDataWriter Write(IDataWriter w)
        => w.Write(this.OwnerId)
            .Write(this.SlotIndex)
            .Write(this.NewContentId);
}

internal class InventoryUpdatedEvent : IEventPayload
{

}
public record struct InventoryItemAddedEvent(Actor Actor, Entity Item) : IEventPayload { }
public record struct InventoryItemMergedEvent(Actor Actor, Entity Existing, int MergeAmount) : IEventPayload { }

public record struct InventoryItemRemovedEvent(Actor Actor, Entity Item) : IEventPayload { }
public record struct BlockInventoryItemAddedEvent(BlockEntity Entity, Entity Item) : IEventPayload { }
public record struct BlockInventoryItemRemovedEvent(BlockEntity Entity, Entity Item) : IEventPayload { }

public record struct ActorHaulingNewItemEvent(Actor Actor, Entity SplitSource) : IEventPayload;
