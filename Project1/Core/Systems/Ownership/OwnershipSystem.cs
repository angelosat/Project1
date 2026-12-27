using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System.Security.Cryptography.Pkcs;
using System.Windows.Forms;

namespace Project1.Core.Systems.Ownership;

[EnsureStaticCtorCall]
public static class OwnershipSystem
{
    static OwnershipSystem()
    {
            
    }

    public static void Claim(Actor actor, Entity item)
    {
        var old = item.OwnerId;

        if (old == actor.RefId)
            return;

        item.OwnerId = actor.RefId;

        actor.World.Events.Post(
            new ItemClaimedEvent(item, actor, actor.World.ResolveOrNull<Actor>(old)));
    }

    extension(Actor actor)
    {
        public bool Owns(Entity item) => item.OwnerId == actor.RefId;
    }
    extension(Entity item)
    {
        public bool IsOwned => item.OwnerId != EntityRefId.Null;
    }
}

[NetworkReplicate]
internal record struct ItemOwnershipTransferEvent(StaticWorld World, EntityRefId Item, EntityRefId NewOwner)
    : IWorldEvent, ISerializableNewNew<ItemOwnershipTransferEvent>
{
    public static ItemOwnershipTransferEvent Create(IDataReader r)
        => new()
        {
            Item = r.ReadEntityRefId(),
            NewOwner = r.ReadEntityRefId()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.Item)
            .Write(this.NewOwner);
    
}

internal record struct ItemClaimedEvent(Entity Item, Actor NewOwner, Actor? PreviousOwner) : IEventPayload;
