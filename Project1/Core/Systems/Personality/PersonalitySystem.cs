using Project1.Core.AI;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.Personality;

[EnsureStaticCtorCall]
public static class PersonalitySystem
{
	static PersonalitySystem()
	{
        Registry.RegisterActorTab("Personality", typeof(PersonalityUI));
        Registry.WorldRegister<PersonalityChangeEvent>(OnPersonalityChange);
	}

    private static void OnPersonalityChange(PersonalityChangeEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        actor.Personality.SetValue(e.Trait, e.Value);
        actor.Stats.MarkDirty();
    }

    public static void RequestPersonalityChange(Actor actor, TraitDef trait, int value)
    {
        RequestPersonalityChange((StaticWorld)actor.World, actor.RefId, trait, value);
    }
    public static void RequestPersonalityChange(StaticWorld world, EntityRefId actorId, TraitDef trait, int value)
    {
        if (world.Net.IsClient)
            throw new System.Exception();
        world.Events.Post(new PersonalityChangeEvent(world, actorId, trait, value));
    }

    extension(Actor actor)
    {
        public float this[TraitDef trait] => actor.Personality.GetValue(trait);
    }
}

[NetworkReplicate]
internal record struct PersonalityChangeEvent(StaticWorld World,
                                              EntityRefId ActorId,
                                              TraitDef Trait,
                                              int Value)
    : IWorldEvent, ISerializableNewNew<PersonalityChangeEvent>
{
    public static PersonalityChangeEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            Trait = r.ReadDef<TraitDef>(),
            Value = r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.Trait)
            .Write(this.Value);
}
