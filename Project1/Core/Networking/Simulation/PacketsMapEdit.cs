using Project1.Core.Blocks;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using System.Linq;

namespace Project1.Core.Networking.Simulation;

[EnsureStaticCtorCall]
internal static class PacketsMapEdit
{
    static readonly PacketId _pMapEdit;
    static PacketsMapEdit()
    {
        //_pMapEdit = Registry.PacketHandlers.Register(OnMapEdit);
        //Registry.MapEventHooksServer.Register<MapEditEvent>(HandleMapEditEvent);
    }

    private static void HandleMapEditEvent(MapEditEvent e)
    {
        var w = e.Context == MapEditContext.Player ? 
            Server.Instance.BeginPacketImmediate(_pMapEdit) : 
            Server.Instance.BeginPacket(_pMapEdit);
        w.Write((int)e.Context);
        w.Write((int)e.Type);
        w.Write(e.MapId);
        w.Write(e.Targets);
        w.Write(e.Block);
        w.Write(e.Material);
        w.Write(e.Data);
        w.Write(e.Variation);
        w.Write(e.Orientation);
    }

    private static void OnMapEdit(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var context = (MapEditContext)r.ReadInt32();
        var type = (MapEditType)r.ReadInt32();
        var mapid = (MapId)r.ReadInt32();
        var map = endpoint.World.Get(mapid);
        var targets = r.ReadListIntVec3().ToHashSet();
        var blockdef = r.ReadDef<BlockDef>();
        var materialdef = r.ReadDef<MaterialDef>();
        var data = r.ReadByte();
        var variation = r.ReadInt32();
        var orientation = r.ReadInt32();
        if (type == MapEditType.Create)
            MapEditSystem.Paint(context, map, targets, blockdef, materialdef, data, variation, orientation);
        else if (type == MapEditType.Replace)
            MapEditSystem.PaintWithOrigin(context, map, targets, blockdef, materialdef, data, variation, orientation);
    }
}
