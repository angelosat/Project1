using Project1.Core.Helpers;
using Project1.Core.Systems.Resources;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.Effects;

public sealed record EffectConfig_ResourceDelta : EffectConfig
{
    public override EffectDef Def => EffectDefOf.ResourceDelta;

    public required ResourceDef Resource;

    public required int Delta;

    public int RandomVariance;

    //int Min => this.Delta - this.RandomVariance;
    //int Max => this.Delta + this.RandomVariance;

    (int min, int max) Range
    {
        get
        {
            var a = Math.Abs(this.Delta - this.RandomVariance);
            var b = Math.Abs(this.Delta + this.RandomVariance);
            return (Math.Min(a, b), Math.Max(a, b));
        }
    }

    public override EffectData CreateData(EffectMetaData metaData)
    {
        var scaledDelta = metaData.Scale * Delta;
        var scaledVariance = metaData.Scale * this.RandomVariance;
        var offset = scaledVariance * (2 * metaData.RandomSample - 1);
        var final = scaledDelta - offset;
        return new EffectData_ResourceDelta()
        {
            Delta = (int)MathF.Round(final, MidpointRounding.AwayFromZero),
            Resource = Resource,
            MetaData = metaData
        };
    }

    public override string GetString(float scaling) =>
        $"{(this.Delta >= 0 ? "Restores" : "Deals")} {this.Range.min} - {this.Range.max} {this.Resource.LabelReadable}";

    protected override void WriteInt(IDataWriter w)
        => w.Write(this.Resource)
            .Write(this.Delta)
            .Write(this.RandomVariance);

    protected override void ReadInt(IDataReader r)
    {
        this.Resource = r.ReadDef<ResourceDef>();
        this.Delta = r.ReadInt32();
        this.RandomVariance = r.ReadInt32();
    }
}

public sealed class EffectData_ResourceDelta : EffectData<EffectConfig_ResourceDelta>
{
    public override EffectDef Def => EffectDefOf.ResourceDelta;

    public required ResourceDef Resource;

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
