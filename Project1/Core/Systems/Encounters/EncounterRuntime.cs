using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Factions;
using Project1.Core.World.Actions;
using Project1.Core.World.Combat;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

internal class EncounterRuntime(int id)
{
    internal int Id = id;

    internal readonly SimulationTick StartTick;

    internal SimulationTick FinishTick;

    readonly HashSet<Actor> Actors = [];

    internal int ActorCount => this.Actors.Count;

    internal bool IsResolved;

    internal bool InCombat;
    bool Complete;

    internal void Add(Actor actor)
    {
        this.Actors.Add(actor);
    }

    internal void Tick()
    {
        if (this.Complete)
            throw new InvalidOperationException($"Ticked a completed encounter.");
        foreach (var actor in this.Actors)
        {
            //var data = ActorCombatAISystem.Decide(attacker, defender);
            //if (data is null)
            //    return;
            //WorldActionSystem.Begin(attacker, data);
            if (!WorldActionSystem.CanAct(actor))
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

    internal void Remove(Actor actor)
    {
        this.Actors.Remove(actor);
    }

    internal void MarkComplete()
    {
        this.Complete = true;
    }

    internal bool IsComplete => this.Complete;
}
