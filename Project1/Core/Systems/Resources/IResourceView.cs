using Project1.Core.Entities;
using Project1.Framework.Serialization;

#nullable enable

namespace Project1.Core.Systems.Resources;

public interface IResourceView
{
    public ResourceDef Def { get; }
    int Value { get; set; }
    float Percentage { get; set; }
    int Max { get; set; }
    int TicksPerRecoverOne { get; set; }
    ResourceThreshold CurrentThreshold { get; }
    bool IsDepleted => this.Percentage <= 0;

    void ApplyDelta(int delta, Entity? source);
    void ApplyAccumulatorRateDelta(float delta);
    void ApplyAccumulatorDelta(float delta);
    float GetThresholdValue(int index);

    IResourceView Write(IDataWriter w);
    IResourceView Read(IDataReader r);
}
