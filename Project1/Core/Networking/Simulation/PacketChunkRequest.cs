using Project1.Framework;

namespace Project1.Core.Networking.Simulation;

[EnsureStaticCtorCall]
class PacketChunkRequest
{
    static readonly int p = Registry.PacketHandlers.Register(Receive);

    internal static void Send(Client client, int playerid)
    {
        var w = client.BeginPacket(p);
        w.Write(playerid);
    }
    internal static void Receive(NetEndpoint net, Packet pck)
    {
        var r = pck.PacketReader;
        var server = net as Server;
        if (server != null)
        {
            "sending chunks".ToConsole();
            var player = net.GetPlayer(r.ReadInt32());
            foreach(var map in server.World.Maps)
            foreach (var ch in map.GetActiveChunks().Values)
                player.PendingChunks.Add((map, ch), Network.Serialize(ch.Write));
        }
    }
}
