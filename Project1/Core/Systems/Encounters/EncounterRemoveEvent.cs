using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.Encounters;

[NetworkReplicate]
internal record struct EncounterRemoveEvent(StaticWorld World, int EncounterId)
    : IWorldEvent, ISerializableNewNew<EncounterRemoveEvent>
{
    #region ISerializableNewNew implementations
    public static EncounterRemoveEvent Create(IDataReader r) => new()
    {
        EncounterId = r.ReadInt32()
    };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.EncounterId);
    #endregion
}
