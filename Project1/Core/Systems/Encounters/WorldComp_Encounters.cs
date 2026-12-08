using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Project1.Core.Systems.Encounters;

internal class WorldComp_Encounters : WorldComp
{

    readonly Dictionary<int, EncounterRuntime> ActiveEncounters = [];

    readonly Dictionary<EntityRefId, int> ActorsToEncounters = [];

    public WorldComp_Encounters(WorldBase world) : base(world)
    {
        world.Events.ListenTo<ActorIncapacitatedEvent>(OnActorIncapacitated);
        world.Events.ListenTo<EncounterActorRemoveEvent>(OnEncounterActorRemove);
    }


    private void OnEncounterActorRemove(EncounterActorRemoveEvent e)
    {
        this.RemoveActors(e.ActorIds);
    }

    private void OnActorIncapacitated(ActorIncapacitatedEvent e)
    {
        if (!this.ActorsToEncounters.TryGetValue(e.Actor.RefId, out var encId))
            return;
        this.TryUpdateCombatStatus(encId);
    }

    private void TryUpdateCombatStatus(int encId)
    {
        var runtime = this.ActiveEncounters[encId];
        if (runtime.InCombat && !runtime.HasHostileActors())
        {
            EncounterSystem.SetCombat(this.World, encId, false);
        }
    }

    EncounterRuntime Create(Actor actor)
    {
        var runtime = new EncounterRuntime(this.World, this.NextId, actor.World.CurrentTick);
        runtime.Add(actor);
        this.ActorsToEncounters.Add(actor.RefId, runtime.Id);
        this.ActiveEncounters.Add(runtime.Id, runtime);
        this.World.Space.Notifier.Notify(); // HACK
        return runtime;
    }

    EncounterRuntime? Get(EntityRefId actorId)
    {
        if (!this.ActorsToEncounters.TryGetValue(actorId, out var runtimeId))
            return null;
        return this.ActiveEncounters[runtimeId];
    }

    EncounterRuntime GetOrCreate(EntityRefId actorId)
    {
        if (!this.ActorsToEncounters.TryGetValue(actorId, out var runtimeId))
            runtimeId = this.Create(this.World.Resolve<Actor>(actorId)).Id;
        return this.ActiveEncounters[runtimeId];
    }

    int NextId => ++field;

    internal IEnumerable<Actor> GetActors(int encounterId)
        => this.ActiveEncounters[encounterId].GetActors();

    internal bool IsEngaged(Actor actor)
    {
        if (!this.ActorsToEncounters.TryGetValue(actor.RefId, out var runtimeId))
            return false;
        return true;
    }

    internal bool IsInCombat(Actor actor)
        => this.Get(actor.RefId)?.InCombat ?? false;

    internal void Join(EntityRefId actorId, EntityRefId targetId)
    {
        var runtime = this.GetOrCreate(targetId);
        var actor = this.World.Resolve<Actor>(actorId);
        runtime.Add(actor);
        this.ActorsToEncounters.Add(actor.RefId, runtime.Id);
        this.World.Space.Notifier.Notify(); // HACK
    }

    internal void Record(EntityRefId targetId, EntityRefId attackerId, int damage)
    {
        var runtime = this.Get(targetId);
        runtime.Record(this.World.CurrentTick, targetId, attackerId, damage);
    }

    internal void RemoveActor(EntityRefId actorId)
    {
        var encounter = this.ActiveEncounters[this.ActorsToEncounters[actorId]];
        encounter.Remove(this.World.Resolve<Actor>(actorId));
        this.ActorsToEncounters.Remove(actorId);
        this.TryUpdateCombatStatus(encounter.Id);
        this.World.Space.Notifier.Notify();
    }

    internal void RemoveActors(IEnumerable<EntityRefId> actorIds)
    {
        foreach (var id in actorIds)
            this.RemoveActor(id);
    }

    internal void RemoveEncounter(int encounterId)
    {
        this.ActiveEncounters.Remove(encounterId);
        this.World.Space.Notifier.Notify();
    }

    internal void SetInCombat(int encounterId, bool v)
    {
        this.ActiveEncounters[encounterId].InCombat = v;
        this.World.Space.Notifier.Notify(); // HACK
    }

    internal void SetInCombat(Actor actor, bool v)
    {
        var enc = this.ActiveEncounters[this.ActorsToEncounters[actor.RefId]];
        if(enc.InCombat != v)
            EncounterSystem.SetCombat(this.World, enc.Id, v);
        //this.ActiveEncounters[this.ActorsToEncounters[actor.RefId]].InCombat = v;
        //this.World.Space.Notifier.Notify(); // HACK
    }

    public override void Tick()
    {
        if (!this.World.Net.IsServer)
            return;
        var toRemove = new List<EncounterRuntime>(this.ActiveEncounters.Count);
        foreach (var combat in this.ActiveEncounters.Values)
        {
            if (combat.IsResolved || combat.ActorCount == 0)
                toRemove.Add(combat);
            else
                combat.Tick();
        }
        foreach (var enc in toRemove)
        {
            EncounterSystem.RemoveEncounter(this.World, enc.Id);
        }
    }
}
