using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.TownReputation;

[EnsureStaticCtorCall]
internal static class ReputationSystem
{
    static ReputationSystem()
    {
        Registry.WorldRegister<EntitySpawnedNewEvent>(OnEntitySpawn);
        Registry.WorldRegister<TownReputationDeltaEvent>(OnTownRepDelta);
    }

    private static void OnTownRepDelta(TownReputationDeltaEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var map = actor.Map;
        var town = map.Town;
        var townRep = town.Reputation;
        townRep.ApplyDeltaInt(actor, e.Delta);
    }

    private static void OnEntitySpawn(EntitySpawnedNewEvent e)
    {
        //var entity = e.World.Resolve(e.EntityId);
        var entity = e.Entity;
        if (entity is not Actor actor)
            return;
        if (actor.IsTownMember)
            return;
        var map = actor.Map;
        var town = map.Town;
        var townRep = town.Reputation;
        townRep.EnsureEntry(actor);
    }

    public static void RequestDelta(Actor actor, int delta)
    {
        if (actor.Net?.IsClient ?? true)
            return;
        var map = actor.Map;
        if (actor.IsTownMember)
            throw new InvalidOperationException();
        var e = new TownReputationDeltaEvent((StaticWorld)map.World, actor.RefId, delta);
   
        map.World.Events.Post(e);
    }

    extension(Actor actor)
    {
    }
}

[NetworkReplicate]
internal record struct TownReputationDeltaEvent(StaticWorld World, EntityRefId ActorId, int Delta)
    : IWorldEvent, ISerializableNewNew<TownReputationDeltaEvent>
{
    public static TownReputationDeltaEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            Delta = r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.Delta);
}
