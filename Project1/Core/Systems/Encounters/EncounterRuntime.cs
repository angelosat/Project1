using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.World.Actions;
using Project1.Core.World.Combat;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;



internal class EncounterRuntime(int id, SimulationTick startTick)
{

    readonly HashSet<Actor> Actors = [];

    bool Complete;

    readonly Queue<Actor> ToRemove = [];

    readonly Dictionary<EntityRefId, EncounterDamageTracker> Trackers = [];

    internal SimulationTick FinishTick;

    internal int Id = id;

    internal bool InCombat;

    internal bool IsResolved;

    internal readonly SimulationTick StartTick = startTick;

    bool TryAction(Actor actor)
    {
        var others = this.Actors.Except([actor]);
        var action = ActorCombatAISystem.DecideNew(actor, others);
        if (action is null)
            return false;
        WorldActionSystem.Begin(actor, action);
        return true;
    }

    internal void Add(Actor actor)
    {
        this.Actors.Add(actor);
    }

    internal void MarkComplete()
    {
        this.Complete = true;
    }

    internal void Record(SimulationTick now, EntityRefId target, EntityRefId source, float damage)
    {
        if (!this.Trackers.TryGetValue(target, out var tracker))
            this.Trackers[target] = tracker = new(target);
        tracker.Add(now, source, damage);
    }

    internal void Remove(Actor actor)
    {
        this.Actors.Remove(actor);
    }

    internal void Tick()
    {
        if (this.Complete)
            throw new InvalidOperationException($"Ticked a completed encounter.");
        foreach (var actor in this.Actors)
        {
            if (!WorldActionSystem.CanAct(actor))
                continue;
            if (!this.TryAction(actor))
                this.ToRemove.Enqueue(actor);
        }
        while (this.ToRemove.TryDequeue(out var actor))
            //this.Actors.Remove(actor);
            EncounterSystem.RemoveActor(actor);
    }

    internal int ActorCount => this.Actors.Count;

    internal bool IsComplete => this.Complete;
}
