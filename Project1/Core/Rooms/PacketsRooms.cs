using Project1.Core.Towns;
using Project1.Core.Entities.Actors;
using Project1.Core.Networking;
using Project1.Framework;
using Project1.Core.Helpers;

namespace Project1.Core.Rooms
{
    static class PacketsRooms
    {
        static readonly int PacketSetOwner, PacketSetRoomType, PacketSetWorkplace, PacketRefresh;
        static PacketsRooms()
        {
            PacketSetOwner = Registry.PacketHandlers.Register(SetOwner);
            PacketSetRoomType = Registry.PacketHandlers.Register(SetRoomType);
            PacketSetWorkplace = Registry.PacketHandlers.Register(SetWorkplace);
            PacketRefresh = Registry.PacketHandlers.Register(Refresh);
        }

        public static void SetRoomType(NetEndpoint net, PlayerData player, Room room, RoomRoleDef roomType)
        {
            if (net is Server)
                room.RoomRole = roomType;
            var w = net.BeginPacketImmediate(PacketSetRoomType);
            w.Write(player.ID);
            w.Write(room.Map.ID);
            w.Write(room.ID);
            w.Write(roomType?.Name ?? "");
        }
        private static void SetRoomType(NetEndpoint net, Packet pck)
        {
            var r = pck.PacketReader;
            var player = net.GetPlayer(r.ReadInt32());
            var mapid = r.ReadMapId();
            var map = net.World.Get(mapid);
            var room = map.Town.RoomManager.GetRoom(r.ReadInt32());
            var roomdef = r.ReadString() is string roomRoleName && !roomRoleName.IsNullEmptyOrWhiteSpace() ? Def.Get<RoomRoleDef>(roomRoleName) : null;
            if (net is Client)
                room.RoomRole = roomdef;
            else
                SetRoomType(net, player, room, roomdef);
        }

        public static void SetOwner(NetEndpoint net, PlayerData player, Room room, Actor owner)
        {
            if (net is Server)
                room.ForceAddOwner(owner);
            var w = net.BeginPacketImmediate(PacketSetOwner);
            w.Write(player.ID);
            w.Write(room.Map.ID);
            w.Write(room.ID);
            w.Write(owner?.RefId ?? -1);
        }
        private static void SetOwner(NetEndpoint net, Packet pck)
        {
            var r = pck.PacketReader;
            var player = net.GetPlayer(r.ReadInt32());
            var mapid = r.ReadMapId();
            var map = net.World.Get(mapid);
            var roomID = r.ReadInt32();
            var room = map.Town.RoomManager.GetRoom(roomID);
            var owner = r.ReadInt32() is int id && id != -1 ? net.World.Resolve<Actor>(id) : null;
            if (net is Server)
                SetOwner(net, player, room, owner);
            else
                room.ForceAddOwner(owner);
        }

        internal static void SetWorkplace(NetEndpoint net, PlayerData player, Room room, Workplace wplace)
        {
            if (net is Server)
                room.SetWorkplace(wplace);
            var w = net.BeginPacketImmediate(PacketSetWorkplace);
            w.Write(player.ID);
            w.Write(room.Map.ID);
            w.Write(room.ID);
            w.Write(wplace?.ID ?? -1);
        }
        private static void SetWorkplace(NetEndpoint net, Packet pck)
        {
            var r = pck.PacketReader;
            var player = net.GetPlayer(r.ReadInt32());
            var mapid = r.ReadMapId();
            var map = net.World.Get(mapid);
            var roomID = r.ReadInt32();
            var room = map.Town.RoomManager.GetRoom(roomID);
            var wplace = r.ReadInt32() is int id && id != -1 ? map.Town.Shops.GetShop(id) : null;

            if (net is Server)
                SetWorkplace(net, player, room, wplace);
            else
                room.SetWorkplace(wplace);
        }

        internal static void Refresh(NetEndpoint net, PlayerData playerData, Room room, IntVec3 center)
        {
            if (net is Server)
                room.InvalidateProperties();
            var w = net.BeginPacketImmediate(PacketRefresh);
            w.Write(playerData.ID);
            w.Write(room.Map.ID);
            w.Write(room.ID);
            w.Write(center);
        }
        private static void Refresh(NetEndpoint net, Packet pck)
        {
            var r = pck.PacketReader;
            var player = net.GetPlayer(r.ReadInt32());
            var mapid = r.ReadMapId();
            var map = net.World.Get(mapid);
            var room = map.Town.RoomManager.GetRoom(r.ReadInt32());
            var center = r.ReadIntVec3();
            if (net is Client)
                room.InvalidateProperties();
            else
                Refresh(net, player, room, center);
        }
    }
}
