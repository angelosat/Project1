using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

[NetworkReplicate]
internal record struct EncounterSetCombatEvent(StaticWorld World, int EncounterId, bool Value)
    : IWorldEvent, ISerializableNewNew<EncounterSetCombatEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterSetCombatEvent Create(IDataReader r) => new()
    {
        EncounterId = r.ReadInt32(),
        Value = r.ReadBoolean()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EncounterId)
            .Write(this.Value);
    #endregion
}
