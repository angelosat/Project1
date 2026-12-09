using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

[NetworkReplicate]
internal record struct EncounterActorRemoveEvent(StaticWorld World, EntityRefId[] ActorIds)
    : IWorldEvent, ISerializableNewNew<EncounterActorRemoveEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterActorRemoveEvent Create(IDataReader r) => new()
    {
        ActorIds = r.ReadArrayEntityRefId()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorIds);
    #endregion
}
