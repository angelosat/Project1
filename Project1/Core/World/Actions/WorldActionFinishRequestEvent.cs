using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Actions;

[NetworkReplicate]
internal record struct WorldActionFinishRequestEvent(StaticWorld World,
                                                    EntityRefId ActorId)
    : IWorldEvent, ISerializableNewNew<WorldActionFinishRequestEvent>
{
    public static WorldActionFinishRequestEvent Create(IDataReader r) =>
        new()
        {
            ActorId = r.ReadEntityRefId(),
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(ActorId);
}
