using Project1.Core.Helpers;
using Project1.Core.Networking.Simulation;
using Project1.Core.Simulation;
using Project1.Framework;
using System.Diagnostics;

namespace Project1.Core.Networking.Packets;

[EnsureStaticCtorCall]
static class PacketChunk
{
    static int p;
    static PacketChunk()
    {
        p = Registry.PacketHandlers.Register(Receive);
    }
    static public Stopwatch swWriteChunkToStream = new();
    static public Stopwatch swReadChunkFromStream = new();
    internal static void Send(INetEndpoint net, MapBase map, byte[] chunkData, PlayerData player)
    {
        //$"Chunk {map.ID}: {chunkData.Length:N0} bytes".ToConsole();
        var server = net as Server;
        var w = player.BeginReliable(p);
        w.Write(map.ID);
        swWriteChunkToStream.Start();
        w.Write(chunkData);
        swWriteChunkToStream.Stop();
    }
    internal static void Receive(NetEndpoint net, Packet pck)
    {
        var r = pck.PacketReader;
        var client = net as Client;

        var mapid = r.ReadMapId();
        var map = client.PendingMaps[mapid];
        swReadChunkFromStream.Start();
        var chunk = Chunk.Create(map, r);
        swReadChunkFromStream.Stop();
        client.ReceiveChunk(mapid, chunk);
        //("chunk received " + chunk.MapCoords.ToString()).ToConsole();
        PacketChunkReceived.Send(client, Client.Instance.PlayerData, mapid, chunk.MapCoords);
        // change screen when player entity is assigned instead of here?
        if (map.AreChunksLoaded)
        {
            PacketChunkRequest.swChunkTransferTotal.Stop();
            $"time spent writing chunks={swWriteChunkToStream.ElapsedMilliseconds} ms".ToConsole();
            $"time spent reading chunks={swReadChunkFromStream.ElapsedMilliseconds} ms".ToConsole();
            $"chunks transfer total={PacketChunkRequest.swChunkTransferTotal.ElapsedMilliseconds} ms".ToConsole();
            $"time spent writing light={Chunk.swWriteLight.ElapsedMilliseconds} ms".ToConsole();
            $"time spent reading light={Chunk.swReadLight.ElapsedMilliseconds} ms".ToConsole();
            GameMode.Current.AllChunksReceived(net, mapid);
        }
    }
}
