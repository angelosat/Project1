using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Actions;
using Project1.Core.World.Frontiers;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

[EnsureStaticCtorCall]
internal static class EncounterSystem
{
    static readonly EncounterDef[] EncounterDefs;

    static EncounterSystem()
    {
        EncounterDefs = [.. Def.Get<EncounterDef>()];

        Registry.WorldRegister<WorldInitializingEvent>(OnWorldInitializing);
    }

    private static void OnWorldInitializing(WorldInitializingEvent e)
    {
        var world = e.World;
        world.Comps.Add(new WorldComp_Encounters(world));
    }

    internal static void Handle(Actor actor, EncounterDef encounter, EncounterContext context)
    {
        //WorldActionSystem.Begin(actor, data);
        var runtime = new EncounterRuntime();
        // TODO pass context and make encounterworkers generic with their context type
        encounter.Worker.InitializeRuntime(runtime);
        actor.World.GetComp<WorldComp_Encounters>().Add(runtime);
    }

    internal static void Roll(Actor actor, FrontierRuntime frontier)
    {
        if (actor.IsIncapacitated)
            return;
        //ArgumentNullException.ThrowIfNull(frontier);
        var world = actor.World;
        var candidates = GetAvailableEncounters(actor).SelectMany(e => e.Worker.GetCandidates(frontier, actor).Where(c => c.encounter is not null)).ToArray();
        var (encounter, context, weight) = candidates.SelectRandomWeighted(world.Random, f => f.weight);
        var data = encounter.Worker.DecideAction(actor, context);
        if (data is null)
            return;
    }

    static IEnumerable<EncounterDef> GetAvailableEncounters(Actor actor)
    {
        throw new NotImplementedException();
        //if (this.GetPoi(actor) is PoIRuntime poi)
        //    return poi.GetEncounters();
        return EncounterDefs;
    }
}
