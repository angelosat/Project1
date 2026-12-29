using Project1.Core.Helpers;
using Project1.Core.Networking.Simulation;
using Project1.Core.Simulation;
using Project1.Framework;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;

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
    //internal static void Send(
    //INetEndpoint net,
    //MapBase map,
    //IReadOnlyList<byte[]> chunks,
    //PlayerData player)
    //{
    //    var server = net as Server;
    //    var w = player.BeginReliable(p);

    //    w.Write(map.ID);
    //    w.Write(chunks.Count);

    //    foreach (var chunkData in chunks)
    //    {
    //        w.Write(chunkData.Length);
    //        w.Write(chunkData);
    //    }
    //}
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
    //internal static void Receive(NetEndpoint net, Packet pck)
    //{
    //    var r = pck.PacketReader;
    //    var client = net as Client;

    //    var mapid = r.ReadMapId();
    //    var map = client.PendingMaps[mapid];

    //    var count = r.ReadInt32();
    //    var chunks = new byte[count][];

    //    for (int i = 0; i < count; i++)
    //    {
    //        var length = r.ReadInt32();
    //        chunks[i] = r.ReadBytes(length);

    //        if (chunks[i].Length != length)
    //            throw new EndOfStreamException("Incomplete chunk payload.");
    //    }

    //    var deserialized = new Chunk[count];

    //    //Parallel.For(0, count, i =>
    //    //{
    //    //    using var stream = new MemoryStream(chunks[i]);
    //    //    using var binaryReader = new BinaryReader(stream);
    //    //    using var reader = new DataReader(binaryReader);

    //    //    deserialized[i] = Chunk.Create(map, reader);
    //    //});
    //    for (int i = 0; i < chunks.Length; i++)
    //    {
    //        using var stream = new MemoryStream(chunks[i]);
    //        using var binaryReader = new BinaryReader(stream);
    //        using var reader = new DataReader(binaryReader);

    //        deserialized[i] = Chunk.Create(map, reader);
    //    }
    //    foreach (var chunk in deserialized)
    //    {
    //        client.ChunkReceived(mapid, chunk);
    //        PacketChunkReceived.Send(client, Client.Instance.PlayerData, mapid, chunk.MapCoords);
    //    }

    //    if (map.AreChunksLoaded)
    //    {
    //        PacketChunkRequest.swChunkTransferTotal.Stop();
    //        $"time spent writing chunks={swWriteChunkToStream.ElapsedMilliseconds} ms".ToConsole();
    //        $"time spent reading chunks={swReadChunkFromStream.ElapsedMilliseconds} ms".ToConsole();
    //        $"chunks transfer total={PacketChunkRequest.swChunkTransferTotal.ElapsedMilliseconds} ms".ToConsole();
    //        $"time spent writing light={Chunk.swWriteLight.ElapsedMilliseconds} ms".ToConsole();
    //        $"time spent reading light={Chunk.swReadLight.ElapsedMilliseconds} ms".ToConsole();
    //        GameMode.Current.AllChunksReceived(net, mapid);
    //    }
    //}
    internal static void Receive(NetEndpoint net, Packet pck)
    {
        var r = pck.PacketReader;
        var client = net as Client;

        var mapid = r.ReadMapId();
        var map = client.PendingMaps[mapid];
        swReadChunkFromStream.Start();
        var chunk = Chunk.Create(map, r);
        swReadChunkFromStream.Stop();
        client.ChunkReceived(mapid, chunk);
        //("chunk received " + chunk.MapCoords.ToString()).ToConsole();
        //PacketChunkReceived.Send(client, Client.Instance.PlayerData, mapid, chunk.MapCoords);
        // change screen when player entity is assigned instead of here?
        if (map.AreChunksLoaded)
        {
            PacketChunkRequest.swChunkTransferTotal.Stop();
            //$"time spent writing chunks={swWriteChunkToStream.ElapsedMilliseconds} ms".ToConsole();
            //$"time spent reading chunks={swReadChunkFromStream.ElapsedMilliseconds} ms".ToConsole();
            //$"chunks transfer total={PacketChunkRequest.swChunkTransferTotal.ElapsedMilliseconds} ms".ToConsole();
            //$"time spent writing light={Chunk.swWriteLight.ElapsedMilliseconds} ms".ToConsole();
            //$"time spent reading light={Chunk.swReadLight.ElapsedMilliseconds} ms".ToConsole();
            GameMode.Current.AllChunksReceived(net, mapid);
        }
    }
}
