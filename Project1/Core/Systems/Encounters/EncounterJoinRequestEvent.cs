using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

[NetworkReplicate]
internal record struct EncounterJoinRequestEvent(StaticWorld World, EntityRefId ActorId, EntityRefId TargetId)// EntityRefId[] ActorIds)
    : IWorldEvent, ISerializableNewNew<EncounterJoinRequestEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterJoinRequestEvent Create(IDataReader r) => new()
    {
        ActorId = r.ReadEntityRefId(),
        TargetId = r.ReadEntityRefId()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.TargetId);
    #endregion
}
