using Project1.Core.Entities.Actors;
using Project1.Core.Networking;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Combat;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.World.Actions;

internal sealed class WorldComp_Actions : WorldComp
{
    readonly static SimulationDuration BaseCooldown = Ticks.FromMinutes(1);

    readonly Dictionary<Actor, WorldActionRuntime> ActiveActions = [];

    readonly Dictionary<EntityRefId, SimulationTick> Cooldowns = [];

    public WorldComp_Actions(WorldBase world) : base(world)
    {
        world.Events.ListenTo<ActorIncapacitatedEvent>(HandleActorIncapacitated);
    }

    private void HandleActorIncapacitated(ActorIncapacitatedEvent e)
    {
        this.Interrupt(e.Actor);
        //this.InterruptWhere(r => r.Data is WorldActionData_Attack attack && attack.TargetId == e.Actor.RefId); // HACK
        this.InterruptWhereTarget(e.Actor.RefId);
    }

    void TickActions()
    {
        foreach (var action in this.ActiveActions.Values.ToArray())
        {
            action.Tick();
            if (action.IsFinished && this.World.Net.IsServer)
            {
                WorldActionSystem.Finish(action.Actor);
                action.Resolve();
            }
        }
    }

    internal WorldActionRuntime Begin(Actor actor, WorldActionData data)
    {
        var runtime = new WorldActionRuntime(actor, data);
        this.ActiveActions.Add(actor, runtime);
        $"{actor} starts {data.Def.LabelReadable} with duration {runtime.Max} ticks".ToConsole();
        this.World.Events.Post(new WorldActionStartedEvent(actor, runtime));
        return runtime;
    }

    internal bool CanAct(Actor actor)
    {
        if (actor.World.GetComp<WorldComp_Actions>().HasActiveAction(actor))
            return false;
        if (this.Cooldowns.TryGetValue(actor.RefId, out var tick) && actor.World.CurrentTick < tick)
            return false;
        this.Cooldowns.Remove(actor.RefId);
        return true;
    }

    internal void Finish(Actor actor)
    {
        if (this.ActiveActions.Remove(actor))
            this.World.Events.Post(new WorldActionFinishedEvent(actor));
        this.SetCooldown(actor, actor.World.CurrentTick + BaseCooldown);
    }

    internal Control GetActorControl(Actor actor, int width)
    {
        var barActivity = new BarNew(
            () => this.GetAction(actor)?.Max ?? 0,
            () => this.GetAction(actor)?.Current ?? 0,
            width,
            () => this.GetStatusText(actor));
        return barActivity;
    }

    internal bool HasActiveAction(Actor actor)
        => this.ActiveActions.ContainsKey(actor);

    internal void Interrupt(Actor actor)
    {
        if (this.ActiveActions.ContainsKey(actor))
            WorldActionSystem.Finish(actor);
    }

    internal void InterruptWhere(Func<WorldActionRuntime, bool> filter)
    {
        foreach (var action in this.ActiveActions.Values.Where(filter))
            WorldActionSystem.Finish(action.Actor);
    }

    internal void InterruptWhereTarget(EntityRefId targetId)
        => this.InterruptWhere(a => a.Data is IEntityTargetedWorldActionData action && action.TargetId == targetId);

    internal void SetCooldown(Actor actor, SimulationTick tick)
        => this.Cooldowns[actor.RefId] = tick;

    public WorldActionRuntime? GetAction(Actor actor)
        => this.ActiveActions.GetValueOrDefault(actor);

    public string GetStatusText(Actor actor)
    {
        var action = this.GetAction(actor);
        if (action is null)
            return "idle";
        return action.GetStatusText();
    }

    public override void Tick()
    {
        this.TickActions(); // moved the client guard inside so i can increment its progress on clients
    }

    internal IEnumerable<Actor> WhereTarget(EntityRefId refId)
        => this.ActiveActions.Values.Where(a => a.Data is IEntityTargetedWorldActionData withTarget
                                                && withTarget.TargetId == refId)
                                    .Select(r => r.Actor);
}
