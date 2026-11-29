using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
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
record struct WorldCombatAttackEvent(StaticWorld World,
                               int CombatId,
                               EntityRefId AttackerId,
                               MeleeAttackResult Result) 
    : IWorldEvent, ISerializableNewNew<WorldCombatAttackEvent>
{
    public static WorldCombatAttackEvent Create(IDataReader r)
    {
        return new()
        {
            CombatId = r.ReadInt32(),
            AttackerId = r.ReadEntityRefId(),
            Result = MeleeAttackResult.Create(r)
        };
    }

    public readonly IDataWriter Write(IDataWriter w)
    {
        w.Write(this.CombatId);
        w.Write(this.AttackerId);
        this.Result.Write(w);
        return w;
    }
}
