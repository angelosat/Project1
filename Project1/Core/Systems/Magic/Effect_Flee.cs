using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Stats;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.Magic;

public sealed record EffectConfig_Flee : EffectConfig
{
    public override EffectDef Def => EffectDefOf.Fled;

    public override EffectData CreateData(EffectMetaData metaData)
        => new EffectData_Flee();

    public override string GetString(float scaling)
        => $"Prevents making flee attempts";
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
    internal override IEnumerable<(StatKey statKey, float value)> GetStatModifiersNew()
        => [(new(StatDefOf.AvoidAmbush, null), 100f)];
}
