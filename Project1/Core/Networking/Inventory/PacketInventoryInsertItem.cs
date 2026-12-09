using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Networking;
using Project1.Core.World.Frontiers;
using Project1.Framework;
using System;

namespace Project1.Core.Networking.Inventory
{
    [EnsureStaticCtorCall]
    static class PacketInventoryInsertItem
    {
        static readonly int p;
        static PacketInventoryInsertItem()
        {
            p = Registry.PacketHandlers.Register(Receive);
        }
        static public void Send(INetEndpoint net, Actor actor, Entity item, FrontierDef area)
        {
            if (net is not Server server)
                throw new Exception();

            var stream = server.BeginPacket(p);
            stream.Write(actor.RefId);
            stream.Write(item.RefId);
            stream.Write(area.Name);
        }
        static public void Receive(NetEndpoint net, Packet pck)
        {
            var r = pck.PacketReader;
            if (net is Server)
                throw new Exception();

            var actorID = r.ReadEntityRefId();
            var itemID = r.ReadEntityRefId();
            var item = net.World.Resolve(itemID) as Entity;
            var actor = net.World.Resolve(actorID) as Actor;
            var area = Def.Get<FrontierDef>(r.ReadString());
            actor.LootFrontier(item, area);
        }
    }
}
