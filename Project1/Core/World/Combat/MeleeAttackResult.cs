using Project1.Core.Entities.Stats;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Gear;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Combat;

record struct MeleeAttackResult(SimulationTick Tick,
                           EntityRefId ActorId,
                           AttackResultTypes Type,
                           DamageInfo Damage,
                           float RawDamage,
                           GearSlotDef BodyPart) : ISerializableNewNew<MeleeAttackResult>
{
    public readonly bool Connected => this.Damage.Value > 0;

    public readonly float DamagePrevented => this.RawDamage - this.Damage.Value;

    public static MeleeAttackResult Create(IDataReader r)
    {
        var tick = (SimulationTick)r.ReadUInt64();
        var actorid = r.ReadEntityRefId();
        var type = (AttackResultTypes)r.ReadInt32();
        var damageval = r.ReadInt32();
        var damagedef = r.ReadDef<DamageDef>();
        var damageinfo = new DamageInfo(damageval, damagedef);
        var rawDamage = r.ReadSingle();
        var bodypart = r.ReadDef<GearSlotDef>();
        return new(tick, actorid, type, damageinfo, rawDamage, bodypart);
    }

    public IDataWriter Write(IDataWriter w)
    {
        w.Write(this.Tick);
        w.Write(this.ActorId);
        w.Write((int)this.Type);
        w.Write(this.Damage.Value);
        w.Write(this.Damage.Type);
        w.Write(this.RawDamage);
        w.Write(this.BodyPart);
        //w.Write(this.DamagePrevented);
        return w;
    }
}

record struct MagicAttackResult(SimulationTick Tick,
                           EntityRefId ActorId,
                           AttackResultTypes Type,
                           DamageInfo Damage,
                           float RawDamage,
                           GearSlotDef BodyPart) : ISerializableNewNew<MagicAttackResult>
{
    public readonly bool Connected => this.Damage.Value > 0;

    public readonly float DamagePrevented => this.RawDamage - this.Damage.Value;

    public static MagicAttackResult Create(IDataReader r)
    {
        var tick = (SimulationTick)r.ReadUInt64();
        var actorid = r.ReadEntityRefId();
        var type = (AttackResultTypes)r.ReadInt32();
        var damageval = r.ReadInt32();
        var damagedef = r.ReadDef<DamageDef>();
        var damageinfo = new DamageInfo(damageval, damagedef);
        var rawDamage = r.ReadSingle();
        var bodypart = r.ReadDef<GearSlotDef>();
        return new(tick, actorid, type, damageinfo, rawDamage, bodypart);
    }

    public IDataWriter Write(IDataWriter w)
    {
        w.Write(this.Tick);
        w.Write(this.ActorId);
        w.Write((int)this.Type);
        w.Write(this.Damage.Value);
        w.Write(this.Damage.Type);
        w.Write(this.RawDamage);
        w.Write(this.BodyPart);
        //w.Write(this.DamagePrevented);
        return w;
    }
}
