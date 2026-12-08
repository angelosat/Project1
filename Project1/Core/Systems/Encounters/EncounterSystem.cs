using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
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
        //Registry.WorldRegister<EncounterActorRemoveEvent>(OnEncounterActorRemove);
        Registry.WorldRegister<EncounterRemoveEvent>(OnEncounterRemove);
        Registry.WorldRegister<EncounterSetCombatEvent>(OnEncounterSetCombat);
        Registry.WorldRegister<WorldMeleeAttackEvent>(OnWorldAttackEvent);
        Registry.WorldRegister<WorldCombatFleeEvent>(OnCombatFlee);
        //Registry.WorldRegister<ActorIncapacitatedEvent>(OnActorIncapacitated);
    }

    //private static void OnActorIncapacitated(ActorIncapacitatedEvent e)
    //{
    //    if(GetComp(e.World).get
    //}

    private static void OnEncounterSetCombat(EncounterSetCombatEvent e)
    {
        GetComp(e.World).SetInCombat(e.EncounterId, e.Value);
    }

    static IEnumerable<EncounterDef> GetAvailableEncounters(Actor actor)
    {
        throw new NotImplementedException();
        //if (this.GetPoi(actor) is PoIRuntime poi)
        //    return poi.GetEncounters();
        return EncounterDefs;
    }

    static WorldComp_Encounters GetComp(WorldBase world) =>
        world.GetComp<WorldComp_Encounters>();

    private static void OnCombatFlee(WorldCombatFleeEvent e)
    {
        if (e.Success)
            GetComp(e.World).RemoveActor(e.ActorId);
    }

    //private static void OnEncounterActorRemove(EncounterActorRemoveEvent e)
    //{
    //    e.World.GetComp<WorldComp_Encounters>().RemoveActors(e.ActorIds);
    //}

    private static void OnEncounterJoinRequest(EncounterJoinRequestEvent e)
        //=> GetComp(e.World).Create(e.ActorIds.Select(id => e.World.Resolve<Actor>(id)));
        => GetComp(e.World).Join(e.ActorId, e.TargetId);

    private static void OnEncounterRemove(EncounterRemoveEvent e)
    {
        e.World.GetComp<WorldComp_Encounters>().RemoveEncounter(e.EncounterId);
    }

    private static void OnWorldAttackEvent(WorldMeleeAttackEvent e)
    {
        var target = e.World.Resolve<Actor>(e.TargetId);
        var comp = GetComp(e.World);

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

    internal static bool IsAvailableForEncounter(Actor a)
        => GetComp(a.World).IsEngaged(a);

    internal static bool IsEngaged(Actor actor) =>
        GetComp(actor.World).IsEngaged(actor);

    internal static bool IsInCombat(Actor actor)
        => GetComp(actor.World).IsInCombat(actor);

    internal static void Join(StaticWorld world, Actor actor, Actor target)// IEnumerable<Actor> actors) =>
        => world.Events.Post(new EncounterJoinRequestEvent(world, actor.RefId, target.RefId));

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

    internal static IEnumerable<Actor> GetActors(StaticWorld world, int encounterId)
        => GetComp(world).GetActors(encounterId);

    extension(Actor actor)
    {
        public bool IsInCombat => IsInCombat(actor);
    }
}

[NetworkReplicate]
internal record struct EncounterJoinRequestEvent(StaticWorld World, EntityRefId ActorId, EntityRefId TargetId)// EntityRefId[] ActorIds)
    : IWorldEvent, ISerializableNewNew<EncounterJoinRequestEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterJoinRequestEvent Create(IDataReader r) => new()
    {
        //ActorIds = r.ReadArrayEntityRefId()
        ActorId = r.ReadEntityRefId(),
        TargetId = r.ReadEntityRefId()
    };

    public readonly IDataWriter Write(IDataWriter w)
        //=> w.Write(this.ActorIds);
        => w.Write(this.ActorId)
            .Write(this.TargetId);
    #endregion
}

[NetworkReplicate]
internal record struct EncounterActorRemoveEvent(StaticWorld World, EntityRefId[] ActorIds)
    : IWorldEvent, ISerializableNewNew<EncounterActorRemoveEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterActorRemoveEvent Create(IDataReader r) => new()
    {
        ActorIds = r.ReadArrayEntityRefId()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorIds);
    #endregion
}

[NetworkReplicate]
internal record struct EncounterRemoveEvent(StaticWorld World, int EncounterId)
    : IWorldEvent, ISerializableNewNew<EncounterRemoveEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterRemoveEvent Create(IDataReader r) => new()
    {
        EncounterId = r.ReadInt32()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EncounterId);
    #endregion
}

[NetworkReplicate]
internal record struct EncounterSetCombatEvent(StaticWorld World, int EncounterId, bool Value)
    : IWorldEvent, ISerializableNewNew<EncounterSetCombatEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterSetCombatEvent Create(IDataReader r) => new()
    {
        EncounterId = r.ReadInt32(),
        Value = r.ReadBoolean()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EncounterId)
            .Write(this.Value);
    #endregion
}
