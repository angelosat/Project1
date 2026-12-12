using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Encounters;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Stats;
using Project1.Framework.Helpers;
using System;

namespace Project1.Core.World.Actions;

internal sealed class WorldActionWorker_LootTreasureNew : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_LootTreasureNew);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var trapChance = .5f;
        var random = actor.World.Random;
        var trapped = random.Roll(trapChance);
        if(trapped)
        {
            var disarmChance = actor[StatDefOf.DisarmTraps];
            var disarmed = random.Roll(disarmChance);
            if(!disarmed)
            {
                ResourcesSystem.RequestApplyDelta(actor, ResourceDefOf.Health, 50, null);
                if (actor.IsIncapacitated)
                    return;
            }
        }
        EncounterSystem.LootTreasure(actor);
    }
}
