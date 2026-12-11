using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Actions;
using Project1.Core.World.Combat;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

internal record struct EncounterConfig(int TreasureCount) : ISerializable
{
    public ISerializable Read(IDataReader r)
    {
        this.TreasureCount = r.ReadInt32();
        return this;
    }

    public readonly void Write(IDataWriter w)
    {
        w.Write(this.TreasureCount);
    }
}

internal class EncounterRuntime(StaticWorld world, int id, SimulationTick startTick, int treasureCount = 0)
{
    internal void ReadConfig(EncounterConfig config)
    {
        this.TreasureCount = config.TreasureCount;
    }

    readonly HashSet<Actor> Actors = [];

    bool Complete;

    readonly Queue<Actor> ToRemove = [];

    readonly Dictionary<EntityRefId, EncounterDamageTracker> Trackers = [];

    readonly StaticWorld World = world;

    internal SimulationTick FinishTick;

    internal int Id = id;

    internal bool InCombat;

    internal bool IsResolved;

    internal int TreasureCount = treasureCount;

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
        var others = this.Actors.Except([actor]);
        var action = ActorCombatAISystem.DecideNonCombat(actor, others);
        if (action is null)
            return false;
        WorldActionSystem.Begin(actor, action);
        return true;
    }

    bool TryNonCombatActionNew(Actor actor)
    {
        var others = this.Actors.Except([actor]);
        if (ActorCombatAISystem.DecideNonCombat(actor, others) is WorldActionData action)
        {
            WorldActionSystem.Begin(actor, action);
            return true;
        }
        if (this.TreasureCount > 0)
        {
            action = new WorldActionData_LootTreasureNew();
            WorldActionSystem.Begin(actor, action);
            return true;
        }
        return false;
    }

    internal void Add(Actor actor)
    {
        this.Actors.Add(actor);
    }

    internal IEnumerable<Actor> GetActors()
    {
        foreach (var actor in this.Actors)
            yield return actor;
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
        bool allActorsHadOpportunity = true;
        bool hasCombatParticipants = false;

        foreach (var actor in this.Actors)
        {
            if (actor.IsIncapacitated)
                continue;

            if (!WorldActionSystem.CanAct(actor))
            {
                allActorsHadOpportunity = false;
                continue;
            }
            if (this.TryCombatAction(actor))
                hasCombatParticipants = true;
            //else if(!this.InCombat && !this.TryNonCombatAction(actor))
            else if(!this.InCombat && !this.TryNonCombatActionNew(actor))
                this.ToRemove.Enqueue(actor);
        }
        while (this.ToRemove.TryDequeue(out var actor))
            EncounterSystem.RemoveActor(actor);
        if (this.InCombat && allActorsHadOpportunity && !hasCombatParticipants)
        {
            EncounterSystem.SetCombat(this.World, this.Id, false);

            var incapacitated = this.Actors.ToLookup(a => a.IsIncapacitated);
            this.World.Events.Post(new CombatFinishedEvent(incapacitated[false], incapacitated[true]));
        }
    }

    internal int ActorCount => this.Actors.Count;

    internal bool IsComplete => this.Complete;
}

internal record struct CombatFinishedEvent(IEnumerable<Actor> Winners, IEnumerable<Actor> Loosers) : IEventPayload;
