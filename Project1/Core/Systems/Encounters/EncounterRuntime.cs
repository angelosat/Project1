using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Factions;
using Project1.Core.World.Actions;
using Project1.Core.World.Combat;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;



internal class EncounterRuntime(StaticWorld world, int id, SimulationTick startTick)
{

    readonly StaticWorld World = world;

    readonly HashSet<Actor> Actors = [];

    bool Complete;

    readonly Queue<Actor> ToRemove = [];

    readonly Dictionary<EntityRefId, EncounterDamageTracker> Trackers = [];

    internal SimulationTick FinishTick;

    internal int Id = id;

    internal bool InCombat;

    internal bool IsResolved;

    internal readonly SimulationTick StartTick = startTick;

    bool TryCombatAction(Actor actor)
    {
        var others = this.Actors.Except([actor]);
        var action = ActorCombatAISystem.DecideNew(actor, others);
        if (action is null)
            return false;
        WorldActionSystem.Begin(actor, action);
        return true;
    }

    bool TryNonCombatAction(Actor actor)
    {
        return false; // TODO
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
        //bool shouldClearCombat = true;

        foreach (var actor in this.Actors)
        {
            if (!WorldActionSystem.CanAct(actor))
                continue;
            if (!this.TryCombatAction(actor))
                this.ToRemove.Enqueue(actor);
            //if (this.TryCombatAction(actor))
            //{
            //    shouldClearCombat = false;
            //    continue;
            //}
            //if (this.TryNonCombatAction(actor))
            //    continue;
            //this.ToRemove.Enqueue(actor);
        }
        while (this.ToRemove.TryDequeue(out var actor))
            EncounterSystem.RemoveActor(actor);
        //if (this.InCombat && shouldClearCombat)
        //    EncounterSystem.SetCombat(this.World, this.Id, false);
    }

    internal IEnumerable<Actor> GetActors()
    {
        foreach (var actor in this.Actors)
            yield return actor;
    }

    internal int ActorCount => this.Actors.Count;

    internal bool IsComplete => this.Complete;

    internal bool HasHostileActors()
    {
        //var byFaction = this.Actors.Where(a => !a.IsIncapacitated).GroupBy(a => a.Faction);
        var factions = this.Actors
           .Where(a => !a.IsIncapacitated)
           .Select(a => a.Faction)
           .Distinct()
           .ToArray();
        for (int i = 0; i < factions.Length; i++)
            for (int j = i + 1; j < factions.Length; j++)
                if (FactionsSystem.AreEnemies(factions[i], factions[j]))
                    return true;

        return false;
    }
}
