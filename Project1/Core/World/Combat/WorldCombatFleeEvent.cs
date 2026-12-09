using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Combat;

[NetworkReplicate]
record struct WorldCombatFleeEvent(StaticWorld World, EntityRefId ActorId, EntityRefId[] AffectedEnemyIds, bool Success)
    : IWorldEvent, ISerializableNewNew<WorldCombatFleeEvent>
{
    public Actor Actor => field ??= this.World.Resolve<Actor>(this.ActorId);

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
