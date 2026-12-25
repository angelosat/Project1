using Project1.Core.Networking;
using Project1.Framework;

namespace Project1.Core.Networking.Packets
{
    [EnsureStaticCtorCall]
    static class PacketMousePosition
    {
        static readonly int _packetTypeId;
        static PacketMousePosition()
        {
            _packetTypeId = Registry.PacketHandlers.Register(Receive);
        }
        static internal void Send(NetEndpoint net, int playerid, InteractionTarget target)
        {
            //var w = net.BeginPacketImmediate(_packetTypeId);
            //w.Write(playerid);
            //target.Write(w);
        }
        static internal void Receive(NetEndpoint net, Packet pck)
        {
            var r = pck.PacketReader;
            var playerid = r.ReadInt32();
            //if (net.World is null)
            //    return;
            //var target = InteractionTarget.Read(net.World, r);
            var target = InteractionTarget.Create(r);
            net.GetPlayer(playerid)?.UpdateTarget(target);
            if (net is Server server)
                Send(server, playerid, target);
        }
    }
}
