using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Actions;

[NetworkReplicate]
internal record struct WorldActionBeginRequestEvent(StaticWorld World,
                                                    EntityRefId ActorId,
                                                    WorldActionData Data)
    : IWorldEvent, ISerializableNewNew<WorldActionBeginRequestEvent>
{
    public static WorldActionBeginRequestEvent Create(IDataReader r) =>
        new()
        {
            ActorId = r.ReadEntityRefId(),
            Data = WorldActionData.Create(r)
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(ActorId)
            .Write(Data);
}
