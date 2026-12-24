using Project1.Core.Entities;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Systems.Resources;

[Obsolete]
internal record struct ResourceDeltaAppliedEvent(Entity Entity, ResourceDef Def, int Delta) : IEventPayload { }

[NetworkReplicate]
internal record struct ResourceDeltaApplicationNewEvent(StaticWorld World,
                                                        EntityRefId TargetId,
                                                        ResourceDef Def,
                                                        float Delta,
                                                        EntityRefId SourceId)
    : IWorldEvent, ISerializableNewNew<ResourceDeltaApplicationNewEvent>
{
    public static ResourceDeltaApplicationNewEvent Create(IDataReader r)
        => new()
        {
            TargetId = r.ReadEntityRefId(),
            Def = r.ReadDef<ResourceDef>(),
            Delta = r.ReadSingle(),
            SourceId = r.ReadEntityRefId(),
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.TargetId)
            .Write(this.Def)
            .Write(this.Delta)
            .Write(this.SourceId);
}

internal record struct ResourceRateDeltaAppliedEvent(Entity Entity, ResourceDef Def, float Delta) : IEventPayload { }
internal record struct ResourceChangedEvent(Entity Entity, ResourceRuntime Resource) : IEventPayload { }
internal record struct BlockResourceDeltaAppliedEvent(MapBase Map, IntVec3 Cell, ResourceDef Def, int Delta) : IEventPayload { }
internal record struct BlockResourceValueSetEvent(MapBase Map, IntVec3 Cell, ResourceDef Def, int Value) : IEventPayload { }