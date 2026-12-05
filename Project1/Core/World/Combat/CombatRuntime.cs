using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Actions;
using System;
using System.Collections.Generic;
using System.Diagnostics;

#nullable enable

namespace Project1.Core.World.Combat;

internal sealed class CombatRuntime(SimulationTick startTick, int id, Actor first, Actor second)
{
    internal readonly int Id = id;

    internal readonly SimulationTick StartTick = startTick;

    internal SimulationTick FinishTick;

    const int PendingCooldown = -1;

    internal readonly Actor First = first, Second = second;

    StaticWorld World => field ??= (StaticWorld)this.First.World;

    readonly List<MeleeAttackResult> Log = [];

    readonly static int BaseCooldown = Ticks.FromMinutes(1);

    bool Started;

    public bool IsUnstarted => !this.Started;

    int CooldownFirst,
        CooldownSecond;

    internal bool IsResolved { get; private set; }

    internal Actor? Winner
    {
        get
        {
            if (!this.IsResolved)
                return null;
            if (this.First.IsIncapacitated)
                return this.Second;
            else if (this.Second.IsIncapacitated)
                return this.First;
            return null;
        }
    }

    internal Actor? Loser
    {
        get
        {
            if (!this.IsResolved)
                return null;
            if (this.First.IsIncapacitated)
                return this.First;
            else if (this.Second.IsIncapacitated)
                return this.Second;
            return null;
        }
    }

    internal void Tick()
    {
        if (this.IsResolved)
            throw new InvalidOperationException("Ticked a resolved combat encounter");

        var world = (StaticWorld)this.First.World;
        if (this.CooldownFirst > 0)
            this.CooldownFirst -= 1;
        else if (this.CooldownFirst == 0 &&
                world.Actions.GetAction(this.First) is null)
            DecideAction(this.First, this.Second);
        else if (this.CooldownFirst == PendingCooldown)
            this.TriggerCooldown(this.First);

        if (this.IsResolved)
            return;

        if (this.IsUnstarted)
            return;

        if (this.CooldownSecond > 0)
            this.CooldownSecond -= 1;
        else if (this.CooldownSecond == 0 &&
            world.Actions.GetAction(this.Second) is null)
            DecideAction(this.Second, this.First);
        else if (this.CooldownSecond == PendingCooldown)
            this.TriggerCooldown(this.Second);
    }

    static int ResetCooldown(Actor actor)
    {
        return BaseCooldown;
    }

    static void DecideAction(Actor attacker, Actor defender)
    {
        var data = ActorCombatAISystem.Decide(attacker, defender);
        if (data is null)
            return;
        WorldActionSystem.Begin(attacker, data);
    }

    internal Actor GetOther(Actor actor)
    {
        return actor == this.First ? this.Second : this.First;
    }

    internal void MarkResolved()
    {
        this.IsResolved = true;
    }

    internal void Record(MeleeAttackResult result)
    {
        this.Log.Add(result);
        if(!this.Started)
        {
            //this.World.Actions.Interrupt(this.Second);
            this.Started = true;
        }
        this.PendCooldown(result.ActorId);
    }

    Actor GetParticipant(EntityRefId actorId)
    {
        if (actorId == this.First.RefId)
            return this.First;
        if (actorId == this.Second.RefId)
            return this.Second;

        throw new ArgumentException(
            $"Invalid {nameof(actorId)} for combat session {this.Id}");
    }

    private void TriggerCooldown(Actor actor)
    {
        if (actor == this.First)
            this.CooldownFirst = ResetCooldown(actor);
        else if (actor == this.Second)
            this.CooldownSecond = ResetCooldown(actor);
        else
            throw new ArgumentException(
                $"Invalid {nameof(actor)} for combat session {this.Id}");
    }

    void PendCooldown(EntityRefId actorId)
    {
        var actor = this.GetParticipant(actorId);
        if (actor == this.First)
            this.CooldownFirst = PendingCooldown;
        else if (actor == this.Second)
            this.CooldownSecond = PendingCooldown;
        else
            throw new ArgumentException(
                $"Invalid {nameof(actor)} for combat session {this.Id}");
    }

    internal bool CanAct(Actor actor)
    {
        if (actor == this.First)
            return this.CooldownFirst == 0;
        else if (actor == this.Second)
            return this.CooldownSecond == 0;

        throw new UnreachableException();
    }
}
