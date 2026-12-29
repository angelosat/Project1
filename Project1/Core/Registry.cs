using Project1.Core.Events;
using Project1.Core.Networking;
using Project1.Core.UI;
using Project1.Framework.Events;
using System;
using System.Collections.Generic;

namespace Project1.Core;

public sealed class Registry
{
    public static readonly PacketRegistry PacketHandlers = new();
    public static readonly EventRegistry GameEvents = new();
    public static readonly EventHooks MapEventHooksServer = new();
    public static readonly EventHooks MapEventHooksClient = new();
    public static readonly EventHooks WorldEventHooksServer = new();
    public static readonly EventHooks WorldEventHooksClient = new();
    //public static readonly EventHooks EndpointHooks = new();
    public static readonly EventHooks PlayerInputEventHooks = new();

    static readonly List<(string label, Type type)> _ActorTabs = new();

    public static IReadOnlyList<(string label, Type type)> ActorTabs => _ActorTabs;

    public static void RegisterActorTab(string label, Type type)
    {
        _ActorTabs.Add((label, type));
    }

    public static void WorldRegister<T>(Action<T> handler) 
        where T : IWorldEvent
    {
        WorldEventHooksServer.Register(handler);
        WorldEventHooksClient.Register(handler);
    }

    public static void Register<T>(Action<T> handler)
        where T : IEventPayload
    {
        WorldEventHooksServer.Register(handler);
        WorldEventHooksClient.Register(handler);
    }
}