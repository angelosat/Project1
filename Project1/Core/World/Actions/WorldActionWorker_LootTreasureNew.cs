using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Encounters;
using System;

namespace Project1.Core.World.Actions;

internal sealed class WorldActionWorker_LootTreasureNew : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_LootTreasureNew);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        EncounterSystem.LootTreasure(actor);
    }
}
