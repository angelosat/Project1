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
    }

    public override int GetInventoryScore(Actor actor, Entity item)
    {
        if (actor.IsTownMember)
            return 0;
        if (item.Def != ItemDefOf.Coins)
            return 0;
        return 100;
    }

    public override int GetSituationalScore(Actor actor, Entity item)
        => 0;

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        if (actor.IsTownMember)
            yield break;
        if (item.Def != ItemDefOf.Coins)
            yield break;

        yield return (new Key(), 100);
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
    {
        return new Key();
    }

    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
        => 0;
}
