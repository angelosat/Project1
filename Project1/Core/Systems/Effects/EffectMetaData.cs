using Project1.Core.Helpers;
using Project1.Core.Systems.Magic;
using Project1.Framework.Serialization;

#nullable enable

namespace Project1.Core.Systems.Effects;

public readonly record struct EffectMetaData : ISerializableNewNew<EffectMetaData>
{
    public SpellSchoolDef? School { get; init; }

    //public float ScaleBonus { get; init; }
    public float ScaleBonus { get; init; }

    //public float Scale => 1f + this.ScaleBonus;

    public EntityRefId Source { get; init; }

    public SpellDef? Spell { get; init; }

    public EffectApplicationType ApplicationType { get; init; }

    public float RandomSample { get; init; }

    public static EffectMetaData Create(IDataReader r)
        => new()
        {
            School = r.ReadDef<SpellSchoolDef>(),
            ScaleBonus = r.ReadSingle(),
            RandomSample = r.ReadSingle()
        };

    public IDataWriter Write(IDataWriter w)
        => w.Write(this.School)
            .Write(this.ScaleBonus)
            .Write(this.RandomSample);
}
