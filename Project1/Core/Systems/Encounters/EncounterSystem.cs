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

    //static WorldComp_Encounters Comp;

    static EncounterSystem()
    {
        EncounterDefs = [.. Def.Get<EncounterDef>()];

        Registry.WorldRegister<WorldInitializingEvent>(OnWorldInitializing);
        Registry.WorldRegister<EncounterBeginRequestEvent>(OnEncounterBeginRequest);
        Registry.WorldRegister<WorldMeleeAttackEvent>(OnWorldAttackEvent);
        Registry.WorldRegister<WorldCombatFleeEvent>(OnCombatFlee);
    }

    private static void OnCombatFlee(WorldCombatFleeEvent e)
    {
        if(e.Success)
            GetComp(e.World).Remove(e.ActorId);
    }

    private static void OnWorldAttackEvent(WorldMeleeAttackEvent e)
    {
        var target = e.World.Resolve<Actor>(e.TargetId);
        if (!IsInCombat(target))
            WorldActionSystem.Interrupt(target);
        GetComp(e.World).SetInCombat(target, true);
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

    private static void OnEncounterBeginRequest(EncounterBeginRequestEvent e)
        //=> Engage(e.World, e.ActorIds.Select(id => e.World.Resolve<Actor>(id)));
        => GetComp(e.World).Create(e.ActorIds.Select(id => e.World.Resolve<Actor>(id)));

    private static void OnWorldInitializing(WorldInitializingEvent e)
    {
        var world = e.World;
        //Comp = new WorldComp_Encounters(world);
        //world.Comps.Add(Comp);
        world.Comps.Add(new WorldComp_Encounters(world));
    }

    internal static void Engage(StaticWorld world, IEnumerable<Actor> actors) =>
        world.Events.Post(new EncounterBeginRequestEvent(world, [.. actors.Select(a => a.RefId)]));

    internal static bool IsEngaged(Actor actor) =>
        GetComp(actor.World).IsEngaged(actor);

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

    internal static bool IsInCombat(Actor actor)
        => GetComp(actor.World).IsInCombat(actor);
}

[NetworkReplicate]
internal record struct EncounterBeginRequestEvent(StaticWorld World, EntityRefId[] ActorIds)
    : IWorldEvent, ISerializableNewNew<EncounterBeginRequestEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterBeginRequestEvent Create(IDataReader r) => new()
    {
        ActorIds = r.ReadArrayEntityRefId()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorIds);
    #endregion
}
