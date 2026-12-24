using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Combat;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;

namespace Project1.Core.World.Actions;

[EnsureStaticCtorCall]
internal static class WorldActionSystem
{
    static WorldActionSystem()
    {
        Registry.WorldRegister<WorldActionBeginRequestEvent>(OnWorldActionBeginRequest);
        Registry.WorldRegister<WorldActionFinishRequestEvent>(OnWorldActionFinishRequest);
        Registry.WorldRegister<WorldCombatFleeEvent>(OnCombatFlee);
        Registry.Register<ActorIncapacitatedEvent>(OnActorIncapacitated);
    }

    private static void OnActorIncapacitated(ActorIncapacitatedEvent e)
        => Interrupt(e.Actor);

    static WorldComp_Actions GetComp(WorldBase world) => world.GetComp<WorldComp_Actions>();

    private static void OnCombatFlee(WorldCombatFleeEvent e)
    {
        if (e.Success)
            e.World.Actions.InterruptWhereTarget(e.Actor.RefId);
    }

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

    internal static WorldActionData CreateData(WorldActionDef def) =>
        ActivatorSafe<WorldActionData>.CreateInstance(def.Worker.DataType);

    internal static void Interrupt(Actor actor)
    {
        (actor.World as StaticWorld).Actions.Interrupt(actor);
    }

    public static void Begin(Actor actor, WorldActionData data)
    {
        if (actor.Net.IsClient)
            throw new InvalidOperationException();
        actor.World.Events.Post(new WorldActionBeginRequestEvent((StaticWorld)actor.World, actor.RefId, data));
    }

    public static bool CanAct(Actor actor) =>
        !actor.IsIncapacitated &&
        actor.World.GetComp<WorldComp_Actions>().CanAct(actor);

    public static void Finish(Actor actor)
    {
        actor.World.Events.Post(new WorldActionFinishRequestEvent((StaticWorld)actor.World, actor.RefId));
    }

    public static bool HasActiveAction(Actor actor)
        => actor.World.GetComp<WorldComp_Actions>().HasActiveAction(actor);

    static public IEnumerable<Actor> WhereTarget(Actor actor)
        => GetComp(actor.World).WhereTarget(actor.RefId);
}
