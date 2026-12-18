using Project1.Framework;
using System;
using System.Diagnostics;

namespace Project1.Core.Networking.Simulation;

[EnsureStaticCtorCall]
sealed class PacketChunkRequest
{
    static readonly int p = Registry.PacketHandlers.Register(Receive);

    internal static void Send(Client client, int playerid)
    {
        var w = client.BeginPacket(p);
        w.Write(playerid);
    }
    public static Stopwatch swChunkSerialize = new();
    public static Stopwatch swChunkTransferTotal = new();
    internal static void Receive(NetEndpoint net, Packet pck)
    {
        swChunkTransferTotal.Start();
        var r = pck.PacketReader;
        if (net is not Server server)
            throw new ArgumentException();
        "sending chunks".ToConsole();
        var player = net.GetPlayer(r.ReadInt32());
        foreach (var map in server.World.Maps)
            foreach (var ch in map.GetActiveChunks().Values)
            {
                swChunkSerialize.Start();
                var data = Network.Serialize(ch.Write);
                swChunkSerialize.Stop();
                player.PendingChunks.Add((map, ch), data);
            }
        $"time spent serializing chunks={swChunkSerialize.ElapsedMilliseconds} ms".ToConsole();
    }
}
