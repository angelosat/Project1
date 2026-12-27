using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using Project1.Core.World.Actions;
using Project1.Core.World.Frontiers;
using System;

namespace Project1.Core.Systems.Encounters;

internal sealed class WorldActionWorker_FindTreasure : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var frontier = actor.Frontier;
        var rand = actor.World.Random;
        if (!frontier.TryFindTreasure(rand, actor, out var treasure))
        {
            actor.AI.State.Log.Write($"Searched for treasure but found nothing");
            return;
        }
        actor.Inventory.Insert(treasure);
        actor.AI.State.Log.Write($"Treasure found! [{treasure.Name}]");
    }
}
