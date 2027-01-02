using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Cash : ItemRoleWorker<ItemRoleWorker_Cash.Key>
{
    internal sealed record Key() : ItemRoleKey(ItemRoleDefOf.Cash)
    {
        protected override void WriteInt(IDataWriter w)
        {
            
        }
        public override string ToString()
            => base.ToString();
    }

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        //if (actor.IsTownMember)
        //    yield break;
        if (item.Def != ItemDefOf.Coins)
            yield break;

        yield return (new Key(), 100);
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => new Key();

    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
        => 0;
}
