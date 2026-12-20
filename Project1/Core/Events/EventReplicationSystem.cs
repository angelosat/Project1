using Project1.Core.Networking;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;

namespace Project1.Core.Events;

[EnsureStaticCtorCall]
internal static class EventReplicationSystem
{
    static EventReplicationSystem()
    {
        var registerMethod = typeof(EventReplicationSystem)
            .GetMethod(nameof(Register), BindingFlags.NonPublic | BindingFlags.Static)!;

        foreach (var eventType in DiscoverReplicatedEvents())
            registerMethod.MakeGenericMethod(eventType).Invoke(null, null);
    }

    private static void RegisterOld<T>()
        where T : IWorldEvent, ISerializableNewNew<T>
    {
        var attribute = typeof(T).GetCustomAttribute<NetworkReplicateAttribute>()!;
        var packetId = Registry.PacketHandlers.Register(Receive<T>);
        Action<T> write = attribute.Mode switch
        {
            NetworkReplicationMode.Simulation =>
                e => e.Write(Server.Instance.BeginPacket(packetId)),

            NetworkReplicationMode.Immediate =>
                e => e.Write(Server.Instance.BeginPacketImmediate(packetId)),

            _ => throw new ArgumentOutOfRangeException(nameof(attribute.Mode))
        };
        Registry.WorldEventHooksServer.Register(write);
        //Registry.WorldEventHooksServer.Register<T>(
        //    e => e.Write(Server.Instance.BeginPacket(packetId)));
    }

    private static void Register<T>()
    where T : IWorldEvent, ISerializableNewNew<T>
    {
        var attribute = typeof(T).GetCustomAttribute<NetworkReplicateAttribute>();
        var usesInterface = typeof(INetworkReplicate).IsAssignableFrom(typeof(T));

        if (attribute is not null && usesInterface)
            throw new InvalidOperationException(
                $"{typeof(T).Name} cannot use both {nameof(NetworkReplicateAttribute)} and {nameof(INetworkReplicate)}.");

        if (attribute is null && !usesInterface)
            throw new InvalidOperationException(
                $"{typeof(T).Name} is not configured for network replication.");

        var packetId = Registry.PacketHandlers.Register(Receive<T>);

        var fixedMode = attribute?.Mode;

        Registry.WorldEventHooksServer.Register<T>(e =>
        {
            var net = e.World.Net;
            if (net is null)
                return;
            if (net.IsClient)
                throw new InvalidOperationException();

            var mode = usesInterface
                ? ((INetworkReplicate)e).ReplicationMode
                : fixedMode!.Value;

            var writer = mode switch
            {
                NetworkReplicationMode.Simulation =>
                    Server.Instance.BeginPacket(packetId),

                NetworkReplicationMode.Immediate =>
                    Server.Instance.BeginPacketImmediate(packetId),

                _ => throw new ArgumentOutOfRangeException(nameof(mode))
            };

            e.Write(writer);
        });
    }

    private static void Receive<T>(NetEndpoint endpoint, Packet packet)
        where T : IWorldEvent, ISerializableNewNew<T>
    {
        var world = (StaticWorld)endpoint.World;
        var e = T.Create(packet.PacketReader);
        e.World = world;
        world.Events.Post(e);
    }

    private static IEnumerable<Type> DiscoverReplicatedEventsOld()
    {
        return typeof(EventReplicationSystem).Assembly
            .GetTypes()
            .Where(t => t.IsDefined(typeof(NetworkReplicateAttribute), false));
    }

    private static IEnumerable<Type> DiscoverReplicatedEvents()
    {
        return typeof(EventReplicationSystem).Assembly
            .GetTypes()
            .Where(t =>
                !t.IsInterface &&
                !t.IsAbstract &&
                !t.ContainsGenericParameters &&
                (
                    t.IsDefined(typeof(NetworkReplicateAttribute), false) ||
                    typeof(INetworkReplicate).IsAssignableFrom(t)
                ));
    }
}