using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Factions;
using Project1.Core.World.Actions;
using Project1.Core.World.Combat;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

internal class EncounterRuntime(int id)
{
    internal int Id = id;

    internal readonly SimulationTick StartTick;

    internal SimulationTick FinishTick;

    readonly HashSet<Actor> Actors = [];

    internal bool IsResolved;

    internal bool InCombat;

    internal void Add(Actor actor)
    {
        this.Actors.Add(actor);
    }

    internal void Tick()
    {
        foreach (var actor in this.Actors)
        {
            //var data = ActorCombatAISystem.Decide(attacker, defender);
            //if (data is null)
            //    return;
            //WorldActionSystem.Begin(attacker, data);
            if (WorldActionSystem.HasActiveAction(actor))
                continue;
            this.Decide(actor);
        }
    }

    void Decide(Actor actor)
    {
        //var others = this.Actors.Except([actor.RefId]).Select(actor.World.Resolve<Actor>);
        var others = this.Actors.Except([actor]);//.Select(actor.World.Resolve<Actor>);
        var byReaction = others.GroupBy(actor.IsEnemy);
        var action = ActorCombatAISystem.DecideNew(actor, others);
        WorldActionSystem.Begin(actor, action);
        //var options = byReaction[true].
    }
}
