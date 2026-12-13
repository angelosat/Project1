using Project1.Core.Entities;
using Project1.Core.Helpers;
using Project1.Framework;

namespace Project1.Core.Networking;

[EnsureStaticCtorCall]
internal class PacketsEntities
{
    static readonly PacketId _pCompUpdated;

    static PacketsEntities()
    {
        _pCompUpdated = Registry.PacketHandlers.Register(OnCompUpdated);

        Registry.WorldEventHooksServer.Register<EntityCompUpdatedEvent>(SendEntityCompUpdated);
    }

    private static void OnCompUpdated(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var entityid = r.ReadEntityRefId();
        var compindex = r.ReadEntityRefId();
        var entity = client.World.Resolve(entityid);
        var comp = entity.Components.GetComp(compindex);
        comp.Read(r);
    }

    private static void SendEntityCompUpdated(EntityCompUpdatedEvent e)
    {
        Server.Instance.BeginPacket(_pCompUpdated)
            .Write(e.Comp.Owner.RefId)
            .Write(e.Comp.RuntimeIndex)
            .Write(e.Comp);
    }
}

