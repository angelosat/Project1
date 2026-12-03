using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Consumables;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_TownScroll : ItemRoleWorker
{
    sealed record Key() : ItemRoleKey(ItemRoleDefOf.TownPortal);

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

    internal override IEnumerable<(ItemRoleKey identity, float score)> GetRoleScores(Actor actor, Entity item)
    {
        if (item.Def != ItemDefOf.Consumable)
            yield break;
        if (item.Profile != ConsumableDefOf.Scroll)
            yield break;
        yield return (new Key(), 100);
    }
}