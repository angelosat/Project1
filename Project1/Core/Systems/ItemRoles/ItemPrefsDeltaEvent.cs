using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Events;
using Project1.Framework.Serialization;

#nullable enable

namespace Project1.Core.Systems.ItemRoles;

internal record struct ItemPrefsDeltaEvent(Actor Actor, (ItemRoleDef role, EntityRefId oldItem, EntityRefId newItem, int score)[] Deltas) : IEventPayload;

[NetworkReplicate]
internal record struct ItemPrefsDeltaEventNew(StaticWorld World, EntityRefId ActorId,
                                              (ItemRoleKey key, EntityRefId newItem, float score)[] Deltas)

    : IWorldEvent, ISerializableNewNew<ItemPrefsDeltaEventNew>
{
    public static ItemPrefsDeltaEventNew Create(IDataReader r)
    {
        var actorid = r.ReadEntityRefId();
        var deltasLength = r.ReadInt32();
        var deltas = new (ItemRoleKey, EntityRefId, float)[deltasLength];
        for (var i = 0; i < deltasLength; i++)
        {
            var roleDef = r.ReadDef<ItemRoleDef>();
            var key = roleDef.Worker.CreateKey(r);
            var item = r.ReadEntityRefId();
            var score = r.ReadSingle();
            deltas[i] = (key, item, score);
        }
        return new()
        {
            ActorId = actorid,
            Deltas = deltas
        };
    }

    public readonly IDataWriter Write(IDataWriter w)
    {
        w.Write(this.ActorId);
        w.Write(this.Deltas.Length);
        for (int i = 0; i < this.Deltas.Length; i++)
        {
            var (role, newItem, score) = this.Deltas[i];
            w.Write(role);
            w.Write(newItem);
            w.Write(score);
        }
        return w;
    }
}
