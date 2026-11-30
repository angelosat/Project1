using Project1.Core.Entities;
using Project1.Framework.Serialization;

#nullable enable

namespace Project1.Core.Systems.Resources;

public record class EntityResourceView(ResourcesComp Comp, ResourceDef Def) : IResourceView
{
    public int Value
    {
        get => Comp.GetValue(Def);
        set => Comp.SetValue(Def, value);
    }
    public float Percentage
    {
        get => Comp.GetPercentage(Def);
        set => Comp.SetPercentage(Def, value);
    }
    public int Max
    {
        get => Comp.GetMax(Def);
        set => Comp.SetMax(Def, value);
    }
    public int TicksPerRecoverOne
    {
        get => Comp.GetTicksPerRecoverOne(Def);
        set => Comp.SetTicksPerRecoverOne(Def, value);
    }

    public int Deficit
         => Comp.GetDeficit(Def);

    //public void ApplyDelta(int delta) => this.Comp.ApplyDelta(this.Def, delta);
    public void ApplyDelta(int delta, Entity? source) =>
        ResourcesSystem.RequestApplyDelta(Comp.Owner, Def, delta, source);

    public void ApplyAccumulatorRateDelta(float delta) => Comp.ApplyAccumulatorRateDelta(Def, delta);

    public void ApplyAccumulatorDelta(float delta) => Comp.ApplyAccumulatorDelta(Def, delta);

    //public ResourceThreshold CurrentThreshold => this.Resource.CurrentThreshold;
    //public float GetThresholdValue(int index) => this.Resource.GetThresholdValue(index);
    public ResourceThreshold CurrentThreshold => Comp.GetCurrentThreshold(Def);
    public float GetThresholdValue(int index) => Comp.GetThresholdValue(Def, index);

    public IResourceView Write(IDataWriter w)
    {
        w.Write(Value);
        w.Write(Max);
        w.Write(TicksPerRecoverOne);
        return this;
    }
    public IResourceView Read(IDataReader r)
    {
        Value = r.ReadInt32();
        Max = r.ReadInt32();
        TicksPerRecoverOne = r.ReadInt32();
        return this;
    }


}

