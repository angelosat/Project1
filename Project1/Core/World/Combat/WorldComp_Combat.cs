using Project1.Core.Entities.Actors;
using Project1.Core.Input.Hotkeys;
using Project1.Core.Simulation;
using Project1.Core.Stats;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Resources;
using Project1.Core.World.Frontiers;
using Project1.Core.World.Rooms;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;

#nullable enable

namespace Project1.Core.World.Combat;

internal sealed class WorldComp_Combat : WorldComp
{
    int NextId => ++field;

    readonly Dictionary<int, CombatRuntime> ActiveCombatSessions = [];

    readonly Dictionary<EntityRefId, int> ActorsToCombat = [];
    readonly List<CombatRuntime> CombatHistory = [];

    public WorldComp_Combat(WorldBase world) : base(world)
    {
        world.Events.ListenTo<CombatBeginEvent>(OnCombatBegin);
        world.Events.ListenTo<CombatEndEvent>(OnCombatEnd);
        world.Events.ListenTo<WorldMeleeAttackEvent>(OnWorldMeleeAttackEvent);
        world.Events.ListenTo<ActorIncapacitatedEvent>(OnActorIncapacitated);
    }

    private void OnActorIncapacitated(ActorIncapacitatedEvent e)
    {
        if (this.Get(e.Actor.RefId) is CombatRuntime session)
            session.MarkResolved();
    }

    private void OnWorldMeleeAttackEvent(WorldMeleeAttackEvent e)
    {
        var runtime = this.Get(e.AttackerId);
        runtime.Record(e.Result);
    }

    private void OnCombatBegin(CombatBeginEvent e)
    {
        this.RegisterCombat(/*e.CombatSessionId,*/
                            this.World.Resolve<Actor>(e.Attacker),
                            this.World.Resolve<Actor>(e.Defender));
    }

    private void OnCombatEnd(CombatEndEvent e)
    {
        this.UnregisterCombat(e.CombatSessionId);
    }

    public void Engage(Actor instigator, Actor target)
    {
        this.World.Events.Post(new CombatBeginEvent(this.World, instigator.RefId, target.RefId));
    }

    public void Cancel(Actor participant)
    {
        if (!this.ActorsToCombat.TryGetValue(participant.RefId, out int runtimeId))
            return;
        var runtime = this.ActiveCombatSessions[runtimeId];
        runtime.MarkResolved();
    }

    public bool IsEngaged(Actor actor)
    {
        if (!this.ActorsToCombat.TryGetValue(actor.RefId, out var combat))
            return false;
        var runtime = this.ActiveCombatSessions[combat];
        if (runtime.IsResolved)
            return false;
        if (runtime.Second == actor && runtime.IsUnstarted)
            return false;
        return true;
    }

    public bool AreAvailableForNewCombat(Actor attacker, Actor defender) => 
        !(this.ActorsToCombat.ContainsKey(attacker.RefId) || this.ActorsToCombat.ContainsKey(defender.RefId));

    public bool CanBeAmbushed(Actor actor) => 
        this.IsAvailableForNewCombat(actor.RefId);

    public bool IsAvailableForNewCombat(EntityRefId actorId)
    {
        if (this.ActorsToCombat.ContainsKey(actorId))
            return false;
        //var avoidance = this.World.Resolve<Actor>(actorId).Stats.GetResolved(StatDefOf.RiskThreshold);
        //if (this.World.Random.Roll(avoidance))
        //    return false;
        return true;
    }

    internal bool AvoidedCombat(Actor actor) =>
        this.World.Random.Roll(actor.Stats.GetResolved(StatDefOf.AvoidAmbush));

    public override void Tick()
    {
        if (!this.World.Net.IsServer)
            return;
        var toRemove = new List<CombatRuntime>(this.ActiveCombatSessions.Count);
        foreach (var combat in this.ActiveCombatSessions.Values)
        {
            if (combat.IsResolved)
                toRemove.Add(combat);
            else
                combat.Tick();
        }
        foreach (var combat in toRemove)
            this.World.Events.Post(new CombatEndEvent(this.World, combat.Id));
    }

    CombatRuntime RegisterCombat(Actor first, Actor second)
    {
        var id = this.NextId;
        var runtime = new CombatRuntime(this.World.CurrentTick, id, first, second);
        this.ActiveCombatSessions.Add(id, runtime);
        this.ActorsToCombat.Add(first.RefId, id);
        this.ActorsToCombat.Add(second.RefId, id);
        ((FrontierManager)this.World.Space).Notifier.Notify(); // HACK
        return runtime;
    }

    void UnregisterCombat(int combatId)
    {
        var combat = this.ActiveCombatSessions[combatId];
        this.ActiveCombatSessions.Remove(combat.Id);
        this.CombatHistory.Add(combat);
        combat.FinishTick = this.World.CurrentTick;
        this.ActorsToCombat.Remove(combat.First.RefId);
        this.ActorsToCombat.Remove(combat.Second.RefId);
        ((FrontierManager)this.World.Space).Notifier.Notify(); // HACK
    }

    internal CombatRuntime? Get(Actor actor)
    {
        if (!this.ActorsToCombat.TryGetValue(actor.RefId, out var combatId))
            return null;
        return this.ActiveCombatSessions[combatId];
    }

    internal CombatRuntime? Get(EntityRefId actorId)
    {
        if (!this.ActorsToCombat.TryGetValue(actorId, out var combatId))
            return null;
        return this.ActiveCombatSessions[combatId];
    }

    internal bool TryGet(Actor actor, out CombatRuntime? runtime)
    {
        if (!this.ActorsToCombat.TryGetValue(actor.RefId, out var combatId))
        {
            runtime = null;
            return false;
        }
        runtime = this.ActiveCombatSessions[combatId];
        return true;
    }
}
