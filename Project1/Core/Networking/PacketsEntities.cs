using Project1.Framework;
using Project1.Core.Helpers;
using Project1.Core.Entities;
using System.Diagnostics;

namespace Project1.Core.Networking;

[EnsureStaticCtorCall]
internal class PacketsEntities
{
    static readonly PacketId _pRegister, _pDispose, _pStackDecrease, _pSpawn, _pDespawn, _pCompUpdated;
    static PacketsEntities()
    {
        _pRegister = Registry.PacketHandlers.Register(OnRegister);
        _pDispose = Registry.PacketHandlers.Register(OnDispose);
        _pStackDecrease = Registry.PacketHandlers.Register(ReceiveEntityStackChanged);
        //_pSpawn = Registry.PacketHandlers.Register(OnSpawn);
        _pDespawn = Registry.PacketHandlers.Register(OnDespawn);
        _pCompUpdated = Registry.PacketHandlers.Register(OnCompUpdated);

        Registry.WorldEventHooksServer.Register<EntityRegisteredEvent>(SendEntityRegistered);
        Registry.WorldEventHooksServer.Register<EntityStackChangedEvent>(SendEntityStackChanged);
        Registry.WorldEventHooksServer.Register<EntityDisposedEvent>(SendEntityDisposed);
        Registry.WorldEventHooksServer.Register<EntityCompUpdatedEvent>(SendEntityCompUpdated);

        Registry.MapEventHooksServer.Register<EntitySpawnedEvent>(SendEntitySpawned);
        Registry.MapEventHooksServer.Register<EntityDespawnedEvent>(SendEntityDespawned);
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

    private static void SendEntityDespawned(EntityDespawnedEvent e)
    {
        Server.Instance.BeginPacket(_pDespawn)
            .Write(e.Entity.RefId);
    }

    private static void OnDespawn(NetEndpoint endpoint, Packet packet)
    {
        var entityId = packet.PacketReader.ReadEntityRefId();
        var entity = endpoint.World.Resolve(entityId);
        if (entity is null)
            return;
        entity.Map.Despawn(entity);
    }

    private static void SendEntitySpawned(EntitySpawnedEvent e)
    {
        throw new UnreachableException();
        var w = 
            e.Immediate ? 
            Server.Instance.BeginPacketImmediate(_pSpawn) 
            :  Server.Instance.BeginPacket(_pSpawn)
            ;
        w
            .Write((int)e.Entity.RefId)
            .Write(e.Map.ID)
            .Write(e.Entity.Global)
            .Write(e.Entity.Velocity);
    }

    //private static void OnSpawn(NetEndpoint endpoint, Packet packet)
    //{
    //    var r = packet.PacketReader;
    //    var id = r.ReadEntityRefId();
    //    var mapid = r.ReadMapId();
    //    var map = endpoint.World.Get(mapid);
    //    var global = r.ReadVector3();
    //    var vel = r.ReadVector3();
    //    var entity = endpoint.World.Resolve(id);
    //    map.Spawn(entity, global, vel);
    //}

    private static void SendEntityStackChanged(EntityStackChangedEvent decreased)
    {
        Server.Instance.BeginPacket(_pStackDecrease)
            .Write(decreased.Entity.RefId)
            .Write(decreased.Delta);
    }
    private static void ReceiveEntityStackChanged(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var entity = client.World.Resolve(r.ReadEntityRefId());
        var amount = r.ReadInt32();
        if (amount < 0)
            entity.Consume(-amount);
        else
            entity.Add(amount);
    }
    private static void SendEntityRegistered(EntityRegisteredEvent e)
    {
        var w = e.Immediate ? Server.Instance.BeginPacketImmediate(_pRegister) : Server.Instance.BeginPacket(_pRegister);
        e.Entity.Write(w);
        //var end = w.Position;
        //if(e.Entity.RefId == 99)
        //{
        //    "test".ToConsole();
        //}
    }
    private static void OnRegister(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        //var start = r.Position;
        var obj = GameObject.Create(r, client.World);
        //var end = r.Position;
        client.World.RegisterInt(obj);
        //if(obj.RefId == 99)
        //{
        //    "test".ToConsole();
        //}
    }
    private static void SendEntityDisposed(EntityDisposedEvent @event)
    {
        Server.Instance.BeginPacket(_pDispose)
            .Write(@event.Entity.RefId);
    }
    private static void OnDispose(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var refid = r.ReadEntityRefId();
        client.World.TryDisposeEntity(refid);
    }
}

