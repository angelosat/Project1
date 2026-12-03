using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Consumables;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_TownScroll : ItemRoleWorker<ItemRoleWorker_TownScroll.Key>
{
    internal sealed record Key() : ItemRoleKey(ItemRoleDefOf.TownPortal)
    {
        protected override void WriteInt(IDataWriter w) { }

        internal static ItemRoleKey Create(IDataReader r)
            => new Key();
    }

    public override int GetInventoryScore(Actor actor, Entity item)
    {
        if (item.Def != ItemDefOf.Consumable)
            return 0;
        if (item.Profile != ConsumableDefOf.Scroll)
            return 0;
        return 100;
    }

    public override int GetSituationalScore(Actor actor, Entity item)
    {
        return -1;
    }

    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
        => -1f;

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        if (item.Def != ItemDefOf.Consumable)
            yield break;
        if (item.Profile != ConsumableDefOf.Scroll)
            yield break;
        yield return (new Key(), 100);
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.Create(r);

  
}
