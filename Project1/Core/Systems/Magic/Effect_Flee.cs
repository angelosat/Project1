using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Simulation;
using Project1.Core.Stats;
using Project1.Core.Systems.Effects;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Magic;

public sealed record EffectConfig_Flee : EffectConfig
{
    public override EffectDef Def => EffectDefOf.Fled;

    public override EffectData CreateData(EffectMetaData metaData)
        => new EffectData_Flee();

    public override string GetString(float scaling)
        => $"Recently fled combat";
}

public sealed class EffectData_Flee : EffectData<EffectConfig_Flee>
{
    public override EffectDef Def => EffectDefOf.Fled;

    public override ISerializable Read(IDataReader r)
        => this;
    public override void Write(IDataWriter w) { }
}

public sealed class Effect_Flee
    : EntityEffectWorker<EffectConfig_Flee, EffectData_Flee>
{
    //protected override void OnPerform(Actor actor, EffectData_Flee dto)
    //    => actor.World.Events.Post(new ActorFledCombatEvent((StaticWorld)actor.World, actor.RefId));

    internal override IEnumerable<(StatDef statDef, float value)> GetStatModifiers(/*Actor actor*//*, EntityEffectWrapper runtime*/)
    {
        yield return (StatDefOf.AvoidCombatEncounter, 100f);
    }
}

//public record struct ActorFledCombatEvent(StaticWorld World, EntityRefId ActorId) : IWorldEvent, ISerializableNewNew<ActorFledCombatEvent>
//{
//    public readonly Actor Actor => this.World.Resolve<Actor>(this.ActorId);

//    public static ActorFledCombatEvent Create(IDataReader r)
//        => new()
//        {
//            ActorId = r.ReadEntityRefId()
//        };

//    public readonly IDataWriter Write(IDataWriter w)
//        => w.Write(this.ActorId);
//}
