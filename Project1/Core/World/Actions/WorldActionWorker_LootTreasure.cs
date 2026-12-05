using Project1.Core.Entities.Actors;
using Project1.Core.World.Frontiers;
using System;

namespace Project1.Core.World.Actions;

internal sealed class WorldActionWorker_LootTreasure : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var rand = actor.World.Random;
        if (!actor.Frontier.TryFindTreasure(rand, actor, out var treasure))
        {
            actor.AI.State.Log.Write($"Searched for treasure but found nothing");
            return;
        }
        if (!actor.AI.ItemPreferences.Wants(treasure))
        {
            actor.AI.State.Log.Write($"I found [{treasure.Name}] but I already have something better");
            return;
        }
        actor.Inventory.InsertAndClaim(treasure);
        actor.AI.State.Log.Write($"Treasure found! [{treasure.Name}]");
    }
}
