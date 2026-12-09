using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Magic;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Combat;

[NetworkReplicate]
record struct WorldSpellAttackEvent(StaticWorld World,
                               EntityRefId AttackerId,
                               EntityRefId TargetId,
                               SpellDef Spell,
                               AttackResultTypes Result)
    : IWorldEvent, ISerializableNewNew<WorldSpellAttackEvent>
{
    public static WorldSpellAttackEvent Create(IDataReader r)
    {
        return new()
        {
            AttackerId = r.ReadEntityRefId(),
            TargetId = r.ReadEntityRefId(),
            Spell = r.ReadDef<SpellDef>(),
            Result = (AttackResultTypes)r.ReadInt32()
        };
    }

    public readonly IDataWriter Write(IDataWriter w)
    {
        w.Write(this.AttackerId);
        w.Write(this.TargetId);
        w.Write(this.Spell);
        w.Write((int)this.Result);
        return w;
    }
}
