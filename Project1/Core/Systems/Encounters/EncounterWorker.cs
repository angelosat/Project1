using Project1.Core.Entities.Actors;
using Project1.Core.World.Actions;
using Project1.Core.World.Frontiers;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Encounters;

internal abstract class EncounterWorker
{
    internal virtual WorldActionData? DecideAction(Actor actor, EncounterContext context)
        => null;

    internal abstract IEnumerable<(EncounterDef encounter, EncounterContext? context, int weight)> GetCandidates(FrontierRuntime frontier, Actor actor);

    internal void InitializeRuntime(EncounterRuntime runtime)
    {
        throw new NotImplementedException();
    }
}
