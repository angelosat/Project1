using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Inventory;
using Project1.Framework.Serialization;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems;

internal static class LootingSystem
{
    internal static void Loot(Actor looter, Actor target)
    {
        var allItems = target.Loot;
        if (allItems.FirstOrDefault() is not Entity item)
            return;
        //looter.Inventory.InsertAndClaim(item, out var targetStack);
        InventorySystem.Give(looter, item, out var targetStack);
        looter.World.Events.Post(new ActorLootedItemEvent((StaticWorld)looter.World, looter.RefId, targetStack.RefId));
    }

    extension(Actor actor)
    {
        public IEnumerable<Entity> Loot 
            => actor.Inventory.GetItems().Union(actor.Gear.GetItems());

        public bool HasLoot
            => get_Loot(actor).Any();
    }
}

[NetworkReplicate]
internal record struct ActorLootedItemEvent(StaticWorld World, EntityRefId ActorId, EntityRefId ItemId)
    : IWorldEvent, ISerializableNewNew<ActorLootedItemEvent>
{
    public static ActorLootedItemEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            ItemId = r.ReadEntityRefId()
        };

    public IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.ItemId);
}
