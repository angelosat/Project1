using Project1.Core.Events;
using Project1.Core.Networking;
using Project1.Framework.Events;
using System;

namespace Project1.Core;

public sealed class Registry
{
    public static readonly PacketRegistry PacketHandlers = new();
    public static readonly EventRegistry GameEvents = new();
    public static readonly EventHooks MapEventHooksServer = new();
    public static readonly EventHooks MapEventHooksClient = new();
    public static readonly EventHooks WorldEventHooksServer = new();
    public static readonly EventHooks WorldEventHooksClient = new();
    public static readonly EventHooks EndpointHooks = new();
    public static readonly EventHooks PlayerInputEventHooks = new();

    public static void NetworkReplicate<T>(Action<T> handler) 
        where T : IWorldEvent
    {
        WorldEventHooksServer.Register(handler);
        WorldEventHooksClient.Register(handler);
    }
}