using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Magic;
using Project1.Framework.Serialization;

#nullable enable

namespace Project1.Core.World.Combat;

[NetworkReplicate]
record struct WorldCombatFleeEvent(StaticWorld World, EntityRefId ActorId, bool Success)
    : IWorldEvent, ISerializableNewNew<WorldCombatFleeEvent>
{
    public Actor Actor => field ??= this.World.Resolve<Actor>(this.ActorId);

    public CombatRuntime? Combat => field ??= this.World.Combat.Get(this.ActorId);

    public static WorldCombatFleeEvent Create(IDataReader r)
    {
        return new()
        {
            ActorId = r.ReadEntityRefId(),
            Success = r.ReadBoolean()
        };
    }

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.Success);
}

[NetworkReplicate]
record struct WorldMeleeAttackEvent(StaticWorld World,
                               //int CombatId,
                               EntityRefId AttackerId,
                               EntityRefId TargetId,
                               MeleeAttackResult Result) 
    : IWorldEvent, ISerializableNewNew<WorldMeleeAttackEvent>
{
    public static WorldMeleeAttackEvent Create(IDataReader r)
    {
        return new()
        {
            //CombatId = r.ReadInt32(),
            AttackerId = r.ReadEntityRefId(),
            TargetId = r.ReadEntityRefId(),
            Result = MeleeAttackResult.Create(r)
        };
    }

    public readonly IDataWriter Write(IDataWriter w)
    {
        //w.Write(this.CombatId);
        w.Write(this.AttackerId);
        w.Write(this.TargetId);
        this.Result.Write(w);
        return w;
    }
}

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
