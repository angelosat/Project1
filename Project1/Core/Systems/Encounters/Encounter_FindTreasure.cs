using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.World.Actions;
using Project1.Core.World.Frontiers;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Encounters;

internal sealed class Encounter_FindTreasure : EncounterWorker
{
    internal override IEnumerable<(EncounterDef encounter, EncounterContext? context, int weight)> GetCandidates(FrontierRuntime frontier, Actor actor)
        => [(EncounterDefOf.FindTreasure, null, frontier.Treasures.Count /** 10*/)];

    internal override WorldActionData? DecideAction(Actor actor, EncounterContext context)
        => new WorldActionData_EnterEncounter { Config = new EncounterConfig(Frontier: actor.Frontier.Def, TreasureCount: 1, ResourceNodeCount: 0) };
}

class TreasureCache
{
    bool Trapped;
    bool Locked;
    bool Opened;
    Entity[] Treasure;
    public TreasureCache()
    {
        throw new NotImplementedException();
    }
}
