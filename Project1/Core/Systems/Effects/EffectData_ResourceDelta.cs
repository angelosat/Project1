using Project1.Core.Helpers;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.Effects;

public sealed record EffectConfig_ResourceDelta : EffectConfig
{
    public override EffectDef Def => EffectDefOf.ResourceDelta;

    public required ResourceDef Resource;

    public required int Delta;

    public override EffectData CreateData(EffectMetaData metaData)
    {
        return new EffectData_ResourceDelta()
        {
            Delta = (int)MathF.Round(metaData.Scale * Delta, MidpointRounding.AwayFromZero),
            Resource = Resource,
            School = metaData.School
        };
    }

    public override string GetString(float scaling) =>
        $"Restores {this.Delta} {this.Resource.LabelReadable}";

    protected override void WriteInt(IDataWriter w)
        => w.Write(this.Resource)
            .Write(this.Delta);

    protected override void ReadInt(IDataReader r)
    {
        this.Resource = r.ReadDef<ResourceDef>();
        this.Delta = r.ReadInt32();
    }
}

public sealed class EffectData_ResourceDelta : EffectData<EffectConfig_ResourceDelta>
{
    public override EffectDef Def => EffectDefOf.ResourceDelta;

    public required ResourceDef Resource;

    public required SpellSchoolDef School;

    public required int Delta;

    protected override bool Matches(EffectConfig_ResourceDelta inc)
    {
        if (this.Resource == inc.Resource)
            return true;

        return false;
    }

    public override void Write(IDataWriter w)
        => w.Write(Resource)
            .Write(Delta);

    public override ISerializable Read(IDataReader r)
    {
        Resource = r.ReadDef<ResourceDef>();
        Delta = r.ReadInt32();
        return this;
    }
}
