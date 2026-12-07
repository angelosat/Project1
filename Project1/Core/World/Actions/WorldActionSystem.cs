using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Combat;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;

namespace Project1.Core.World.Actions;

[EnsureStaticCtorCall]
internal static class WorldActionSystem
{
    static WorldActionSystem()
    {
        Registry.WorldRegister<WorldActionBeginRequestEvent>(OnWorldActionBeginRequest);
        Registry.WorldRegister<WorldActionFinishRequestEvent>(OnWorldActionFinishRequest);
        Registry.WorldRegister<WorldCombatFleeEvent>(OnCombatFlee);

        //Registry.WorldRegister<WorldMeleeAttackEvent>(OnAttack);
    }

    private static void OnCombatFlee(WorldCombatFleeEvent e)
    {
        if(e.Success)
            e.World.Actions.InterruptWhere(r => r.Data is WorldActionData_Attack attack && attack.TargetId == e.ActorId); // HACK
    }

    //private static void OnAttack(WorldMeleeAttackEvent e)
    //{
    //    var target = e.World.Resolve<Actor>(e.TargetId);
    //    if (!CombatSystem.IsInCombat(target))
    //        Interrupt(target);
    //}

    private static void OnWorldActionBeginRequest(WorldActionBeginRequestEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        e.World.Actions.Begin(actor, e.Data);
    }

    private static void OnWorldActionFinishRequest(WorldActionFinishRequestEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        e.World.Actions.Finish(actor);
    }

    public static void Begin(Actor actor, WorldActionData data)
    {
        if (actor.Net.IsClient)
            throw new InvalidOperationException();
        actor.World.Events.Post(new WorldActionBeginRequestEvent((StaticWorld)actor.World, actor.RefId, data));
    }

    public static void Finish(Actor actor)
    {
        //if (actor.Net.IsClient)
        //    throw new InvalidOperationException();
        actor.World.Events.Post(new WorldActionFinishRequestEvent((StaticWorld)actor.World, actor.RefId));
    }

    internal static WorldActionData CreateData(WorldActionDef def) => 
        ActivatorSafe<WorldActionData>.CreateInstance(def.Worker.DataType);

    public static bool HasActiveAction(Actor actor) =>
        actor.World.GetComp<WorldComp_Actions>().HasActiveAction(actor);

    public static bool CanAct(Actor actor) =>
        !actor.IsIncapacitated &&
        !actor.World.GetComp<WorldComp_Actions>().HasActiveAction(actor);

    internal static void Interrupt(Actor other)
    {
        (other.World as StaticWorld).Actions.Interrupt(other);
    }
}
