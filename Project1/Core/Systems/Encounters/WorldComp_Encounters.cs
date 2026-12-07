using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.World.Combat;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Project1.Core.Systems.Encounters;

internal class WorldComp_Encounters : WorldComp
{
    int NextId => ++field;

    readonly Dictionary<int, EncounterRuntime> ActiveEncounters = [];

    readonly Dictionary<EntityRefId, int> ActorsToEncounters = [];


    public WorldComp_Encounters(WorldBase world) : base(world)
    {

    }

    //internal void Add(EncounterRuntime runtime)
    //{
    //    runtime.Id = NextId;
    //    this.ActiveEncounters.Add(runtime.Id, runtime);
    //}

    internal void Create(IEnumerable<Actor> actors)
    {
        var runtime = new EncounterRuntime(this.NextId);
        //if (actors.First().Net.IsClient)
        //    throw new Exception();
        foreach (var a in actors)
        {
     
            runtime.Add(a);
            this.ActorsToEncounters.Add(a.RefId, runtime.Id);
        }
        this.ActiveEncounters.Add(runtime.Id, runtime);
    }

    internal bool IsEngaged(Actor actor)
    {
        if (!this.ActorsToEncounters.TryGetValue(actor.RefId, out var runtimeId))
            return false;
        var runtime = this.ActiveEncounters[runtimeId];
        if (runtime.IsResolved)
            return false;
        //if (runtime.Second == actor && runtime.IsUnstarted)
        //    return false;
        return true;
    }

    public override void Tick()
    {
        if (!this.World.Net.IsServer)
            return;
        var toRemove = new List<EncounterRuntime>(this.ActiveEncounters.Count);
        foreach (var combat in this.ActiveEncounters.Values)
        {
            if (combat.IsResolved)
                toRemove.Add(combat);
            else
                combat.Tick();
        }
        foreach (var combat in toRemove)
            this.World.Events.Post(new CombatEndEvent(this.World, combat.Id));
    }

    internal bool IsInCombat(Actor actor)
        //=> this.ActiveEncounters[this.ActorsToEncounters[actor.RefId]].InCombat;
        => this.Get(actor.RefId)?.InCombat ?? false;

    EncounterRuntime? Get(EntityRefId actorId)
    { 
        if (!this.ActorsToEncounters.TryGetValue(actorId, out var runtimeId))
            return null;
        return this.ActiveEncounters[runtimeId];
    }

    internal void SetInCombat(Actor actor, bool v)
        => this.ActiveEncounters[this.ActorsToEncounters[actor.RefId]].InCombat = v;

    internal void Remove(EntityRefId actorId)
    {
        var encounter = this.ActiveEncounters[this.ActorsToEncounters[actorId]];
        encounter.Remove(this.World.Resolve<Actor>(actorId));
        this.ActorsToEncounters.Remove(actorId);
        if (encounter.ActorCount > 1)
            return;
        this.ActorsToEncounters.Remove(encounter.Id);
        encounter.MarkComplete();
    }
}
