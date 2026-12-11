using Microsoft.Extensions.Logging;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Magic;
using Project1.Core.World.Actions;
using Project1.Core.World.Combat;
using Project1.Core.World.Frontiers;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

[EnsureStaticCtorCall]
internal static class EncounterSystem
{
    static readonly EncounterDef[] EncounterDefs;

    static EncounterSystem()
    {
        EncounterDefs = [.. Def.Get<EncounterDef>()];

        Registry.WorldRegister<WorldInitializingEvent>(OnWorldInitializing);
        Registry.WorldRegister<EncounterJoinRequestEvent>(OnEncounterJoinRequest);
        Registry.WorldRegister<EncounterJoinRequestNewEvent>(OnEncounterJoinRequest);
        Registry.WorldRegister<EncounterRemoveEvent>(OnEncounterRemove);
        Registry.WorldRegister<EncounterSetCombatEvent>(OnEncounterSetCombat);
        Registry.WorldRegister<WorldMeleeAttackEvent>(OnWorldAttack);
        Registry.WorldRegister<EffectResourceDeltaAppliedEvent>(OnEffectResourceDeltaApplied);
        Registry.WorldRegister<WorldCombatFleeEvent>(OnCombatFlee);
        Registry.WorldRegister<RequestNewEncounterEvent>(OnRequestNewEncounter);
    }

    

    static IEnumerable<EncounterDef> GetAvailableEncounters(Actor actor)
    {
        throw new NotImplementedException();
        //if (this.GetPoi(actor) is PoIRuntime poi)
        //    return poi.GetEncounters();
        return EncounterDefs;
    }

    private static void OnCombatFlee(WorldCombatFleeEvent e)
    {
        if (!e.Success)
            return;
        var comp = e.World.Encounters;
        comp.RemoveActor(e.ActorId);
    }

    internal static IEnumerable<Actor> GetCurrentEnemiesOf(Actor actor)
        => actor.World.Encounters.GetEnemiesOf(actor);

    private static void OnEffectResourceDeltaApplied(EffectResourceDeltaAppliedEvent e)
    {
        var target = e.World.Resolve<Actor>(e.TargetId);
        var comp = e.World.Encounters;

        if (e.Delta >= 0)
            return;

        if (!IsInCombat(target))
        {
            WorldActionSystem.Interrupt(target);
            comp.SetInCombat(target, true);
        }

        comp.Record(e.TargetId, e.SourceId, -e.Delta);
    }

    private static void OnEncounterJoinRequest(EncounterJoinRequestEvent e)
        => e.World.Encounters.Join(e.ActorId, e.TargetId);

    private static void OnEncounterJoinRequest(EncounterJoinRequestNewEvent e)
        => e.World.Encounters.Join(e.ActorId, e.EncounterId);

    private static void OnRequestNewEncounter(RequestNewEncounterEvent e)
        => e.World.Encounters.Create(e.ActorId, e.Config);

    private static void OnEncounterRemove(EncounterRemoveEvent e)
    {
        e.World.Encounters.RemoveEncounter(e.EncounterId);
    }

    private static void OnEncounterSetCombat(EncounterSetCombatEvent e)
    {
        e.World.Encounters.SetInCombat(e.EncounterId, e.Value);
    }

    private static void OnWorldAttack(WorldMeleeAttackEvent e)
    {
        var target = e.World.Resolve<Actor>(e.TargetId);
        var comp = e.World.Encounters;

        if (!IsInCombat(target))
        {
            WorldActionSystem.Interrupt(target);
            comp.SetInCombat(target, true);
        }

        comp.Record(e.TargetId, e.AttackerId, e.Result.Damage.Value);
    }

    private static void OnWorldInitializing(WorldInitializingEvent e)
    {
        var world = e.World;
        world.Comps.Add(new WorldComp_Encounters(world));
    }

    internal static IEnumerable<Actor> GetActors(StaticWorld world, int encounterId)
        => world.Encounters.GetActors(encounterId);

    internal static bool IsAvailableForEncounter(Actor actor)
        => actor.World.Encounters.IsEngaged(actor);

    internal static bool IsEngaged(Actor actor) =>
        actor.World.Encounters.IsEngaged(actor);

    internal static bool IsInCombat(Actor actor)
        => actor.World.Encounters.IsInCombat(actor);

    internal static void Join(StaticWorld world, Actor actor, Actor target)// IEnumerable<Actor> actors) =>
        => world.Events.Post(new EncounterJoinRequestEvent(world, actor.RefId, target.RefId));

    internal static void Join(StaticWorld world, Actor actor, int encounterId)// IEnumerable<Actor> actors) =>
       => world.Events.Post(new EncounterJoinRequestNewEvent(world, actor.RefId, encounterId));

    internal static void RemoveActor(Actor actor)
    {
        actor.World.Events.Post(new EncounterActorRemoveEvent((StaticWorld)actor.World, [actor.RefId]));
    }

    internal static void RemoveEncounter(StaticWorld world, int id)
    {
        world.Events.Post(new EncounterRemoveEvent(world, id));
    }

    internal static void Roll(Actor actor, FrontierRuntime frontier)
    {
        if (actor.IsIncapacitated)
            return;
        //ArgumentNullException.ThrowIfNull(frontier);
        var world = actor.World;
        var candidates = GetAvailableEncounters(actor).SelectMany(e => e.Worker.GetCandidates(frontier, actor).Where(c => c.encounter is not null)).ToArray();
        var (encounter, context, weight) = candidates.SelectRandomWeighted(world.Random, f => f.weight);
        var data = encounter.Worker.DecideAction(actor, context);
        if (data is null)
            return;
    }

    internal static void SetCombat(StaticWorld world, int encounterId, bool value)
        => world.Events.Post(new EncounterSetCombatEvent(world, encounterId, value));

    //internal static int RequestNewEncounter(StaticWorld world, EncounterConfig config)
    //    //=> world.Encounters.Create(config)
    //    => world.Events.Post(new RequestNewEncounterEvent(world, config));

    internal static void LootTreasure(Actor actor)
    {
        actor.World.Encounters.LootTreasure(actor);
    }

    internal static void Start(StaticWorld world, Actor actor, EncounterConfig config)
        => world.Events.Post(new RequestNewEncounterEvent(world, actor.RefId, config));

    extension(Actor actor)
    {
        public bool IsInCombat => IsInCombat(actor);
    }

    extension(WorldBase world)
    {
        public WorldComp_Encounters Encounters => world.GetComp<WorldComp_Encounters>();
    }
}

[NetworkReplicate]
internal record struct RequestNewEncounterEvent(StaticWorld World, EntityRefId ActorId, EncounterConfig Config)
    : IWorldEvent, ISerializableNewNew<RequestNewEncounterEvent>
{
    public static RequestNewEncounterEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            Config = (EncounterConfig)(new EncounterConfig().Read(r))
        };

    public readonly IDataWriter Write(IDataWriter w)
    {
        w.Write(this.ActorId);
        this.Config.Write(w);
        return w;
    }
}
