using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.Systems.Magic;

[NetworkReplicate]
public record struct ActorLearnSpellEvent(StaticWorld World, EntityRefId ActorId, SpellDef SpellDef)
    : IWorldEvent, ISerializableNewNew<ActorLearnSpellEvent>
{
    #region ISerializableNewNew implementations
    public static ActorLearnSpellEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            SpellDef = r.ReadDef<SpellDef>()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w
        .Write(this.ActorId)
        .Write(this.SpellDef);
    #endregion
}
