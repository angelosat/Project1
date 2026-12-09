using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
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
        looter.Inventory.InsertAndClaim(item);
    }

    extension(Actor actor)
    {
        public IEnumerable<Entity> Loot 
            => actor.Inventory.GetItems().Union(actor.Gear.GetItems());

        public bool HasLoot
            => get_Loot(actor).Any();
    }
}
