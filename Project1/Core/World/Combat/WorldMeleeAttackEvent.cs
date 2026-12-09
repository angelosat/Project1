using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Combat;

[NetworkReplicate]
record struct WorldMeleeAttackEvent(StaticWorld World,
                               EntityRefId AttackerId,
                               EntityRefId TargetId,
                               MeleeAttackResult Result) 
    : IWorldEvent, ISerializableNewNew<WorldMeleeAttackEvent>
{
    public static WorldMeleeAttackEvent Create(IDataReader r)
    {
        return new()
        {
            AttackerId = r.ReadEntityRefId(),
            TargetId = r.ReadEntityRefId(),
            Result = MeleeAttackResult.Create(r)
        };
    }

    public readonly IDataWriter Write(IDataWriter w)
    {
        w.Write(this.AttackerId);
        w.Write(this.TargetId);
        this.Result.Write(w);
        return w;
    }
}
