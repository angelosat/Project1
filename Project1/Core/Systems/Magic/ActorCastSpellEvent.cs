using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.Systems.Magic;

[NetworkReplicate]
public record struct ActorCastSpellEvent(StaticWorld World, EntityRefId ActorId, EntityRefId TargetId, SpellDef SpellDef)
    : IWorldEvent, ISerializableNewNew<ActorCastSpellEvent>
{
    #region ISerializableNewNew implementations
    public static ActorCastSpellEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            TargetId = r.ReadEntityRefId(),
            SpellDef = r.ReadDef<SpellDef>()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w
        .Write(this.ActorId)
        .Write(this.TargetId)
        .Write(this.SpellDef);
    #endregion
}
