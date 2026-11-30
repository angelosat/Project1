using Project1.Core.Entities.Stats;
using Project1.Core.Helpers;
using Project1.Core.Systems.Resources;
using Project1.Framework.Serialization;
using SharpDX.Direct2D1.Effects;
using System;
using System.Collections.Generic;

#nullable enable

namespace Project1.Core.Systems.Effects;

public sealed record EffectConfig_ResourceDelta : EffectConfig
{
    public required DamageDef DamageType;

    public required int Delta;

    public int RandomVariance;

    public required ResourceDef Resource;

    (int min, int max) GetRange(float scale)
    {
        var (min, max) = Range;
        return ((int)(min * scale), (int)(max * scale));
    }

    (int min, int max) Range
    {
        get
        {
            var a = Math.Abs(this.Delta - this.RandomVariance);
            var b = Math.Abs(this.Delta + this.RandomVariance);
            return (Math.Min(a, b), Math.Max(a, b));
        }
    }

    protected override void ReadInt(IDataReader r)
    {
        this.Resource = r.ReadDef<ResourceDef>();
        this.Delta = r.ReadInt32();
        this.RandomVariance = r.ReadInt32();
        this.DamageType = r.ReadDef<DamageDef>();
    }

    protected override void WriteInt(IDataWriter w)
        => w.Write(this.Resource)
            .Write(this.Delta)
            .Write(this.RandomVariance)
            .Write(this.DamageType);

    internal override IEnumerable<string> ConfigErrors()
    {
        if (this.RandomVariance < 0)
            yield return "Random variance cannot be negative.";

        if (this.RandomVariance > Math.Abs((long)this.Delta))
            yield return "Random variance cannot exceed the absolute delta.";
    }

    public override EffectData CreateData(EffectMetaData metaData)
    {
        var scaledDelta = metaData.Scale * this.Delta;
        var scaledVariance = metaData.Scale * this.RandomVariance;
        var offset = scaledVariance * (2 * metaData.RandomSample - 1);
        var final = scaledDelta - offset;
        return new EffectData_ResourceDelta()
        {
            Delta = this.Round(final),//(int)MathF.Round(final, MidpointRounding.AwayFromZero),
            Resource = this.Resource,
            DamageType = this.DamageType,
            MetaData = metaData
        };
    }

    int RoundScaledDelta(float scale) => (int)MathF.Round(this.Delta * scale, MidpointRounding.AwayFromZero);
    int RoundScaled(float value, float scale) => (int)MathF.Round(value * scale, MidpointRounding.AwayFromZero);
    int Round(float value) => (int)MathF.Round(value, MidpointRounding.AwayFromZero);

    public override string GetString(float scale)
    {
        var final = this.Round(this.Delta * scale);
        var (min, max) = this.GetRange(scale);
        return $"{(final >= 0 ? "Restores" : "Damages")} {(this.RandomVariance > 0 ? $"{min} - {max}" : $"{Math.Abs(final)}")} {this.Resource.LabelReadable} [{this.DamageType.LabelReadable}]";
    }

    public override EffectDef Def => EffectDefOf.ResourceDelta;
}

public sealed class EffectData_ResourceDelta : EffectData<EffectConfig_ResourceDelta>
{

    public required int Delta;

    public required ResourceDef Resource;

    public required DamageDef DamageType;

    protected override bool Matches(EffectConfig_ResourceDelta inc)
    {
        if (this.Resource == inc.Resource)
            return true;

        return false;
    }

    public override ISerializable Read(IDataReader r)
    {
        Resource = r.ReadDef<ResourceDef>();
        Delta = r.ReadInt32();
        DamageType = r.ReadDef<DamageDef>();
        return this;
    }

    public override void Write(IDataWriter w)
        => w.Write(Resource)
            .Write(Delta)
            .Write(this.DamageType);

    public override EffectDef Def => EffectDefOf.ResourceDelta;
}
