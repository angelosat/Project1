using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Construction.Tools;
using Project1.Core.Helpers;
using Project1.Core.Input;
using Project1.Core.Networking;
using Project1.Core.Screens;
using Project1.Core.Systems.Construction;
using Project1.Core.Towns.Constructions;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Construction.Packets;

[EnsureStaticCtorCall]
static class PacketDesignateConstruction
{
    static readonly PacketId _pDesignate, _pRemoveExplicitly;
    static PacketDesignateConstruction()
    {
        _pDesignate = Registry.PacketHandlers.Register(ReceiveBulkDesignation);
        _pRemoveExplicitly = Registry.PacketHandlers.Register(ReceiveRemoveExplicitly);
        Registry.PlayerInputEventHooks.Register<PlayerCancelledConstructionEvent>(OnPlayerCancelledConstruction);
    }

    private static void OnPlayerCancelledConstruction(PlayerCancelledConstructionEvent e)
    {
        if (Ingame.Net.IsServer)
        {
            var map = Ingame.Net.World.Get(e.MapId);
            var comp = map.GetBlockEntity(e.Targets.First()).GetComp<BlockConstructionComp>();
            ConstructionSystem.PlayerCancel(comp);
            //Ingame.Net.World.Get(e.MapId).Town.ConstructionsManager.RemoveNew(e.Targets);
        }
        SendServerRequest(Client.Instance, e.MapId, e.Targets);
    }
    static void SendServerRequest(NetEndpoint net, MapId mapid, List<IntVec3> targets)
    {
        net.BeginPacketImmediate(_pRemoveExplicitly)
            .Write((int)SelectionType.List)
            .Write(mapid)
            .Write(targets);
    }
    private static void ReceiveRemoveExplicitly(NetEndpoint endpoint, Packet packet)
    {
        var server = (Server)endpoint;
        var r = packet.PacketReader;
        var mapid = r.ReadMapId();
        var map = server.World.Get(mapid);
        var selectionType = (SelectionType)r.ReadInt32();
        List<IntVec3> cells;
        switch (selectionType)
        {
            case SelectionType.List:
                cells = r.ReadListIntVec3();
                break;

            case SelectionType.Box:
                var a = r.ReadIntVec3();
                var b = r.ReadIntVec3();
                cells = new BoundingBox(a, b).ToListIntVec3();
                break;

            default:
                throw new InvalidOperationException();
        }

        // HACK
        var comp = map.GetBlockEntity(cells.First()).GetComp<BlockConstructionComp>();
        ConstructionSystem.PlayerCancel(comp); 
    }
    internal static void SendRemove(NetEndpoint net, ToolBlockBuild.Args a)
    {
        Send(net, a, default);
    }
    static public void Send(NetEndpoint net, ToolBlockBuild.Args a, ConstructionDesignationArgs args)
    {
        var w = net.BeginPacketImmediate(_pDesignate);
        a.Write(w);
        args.Write(w);
    }
    static public void ReceiveBulkDesignation(NetEndpoint net, Packet pck)
    {
        var r = pck.PacketReader;
        var args = new ToolBlockBuild.Args(r);
        var map = net.World.Get(args.MapId);
        var constructionArgs = ConstructionDesignationArgs.Create(r);
        ConstructionSystem.Designate(map, args.ToolDef, args.Begin, args.End, constructionArgs);
    }
}

