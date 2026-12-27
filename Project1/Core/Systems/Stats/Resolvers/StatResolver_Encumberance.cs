using Microsoft.Xna.Framework;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Stats;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_Encumberance : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var haulWeight = actor.Hauled?.TotalWeight ?? 0;
        if (haulWeight == 0)
            return 0;
        var maxWeight = 1;// StatDefOf.MaxHaulWeight.CalculateFor(actor); // TODO wtf?
        var ratio = haulWeight / maxWeight;
        ratio = MathHelper.Clamp(ratio, 0, 1);
        return ratio;
    }

    //public override float CalculateActorStat(StatKey key, Actor actor)
    //{
    //    var haulWeight = actor.Hauled?.TotalWeight ?? 0;
    //    if (haulWeight == 0)
    //        return 0;
    //    var maxWeight = StatDefOf.MaxHaulWeight.CalculateFor(actor); // TODO wtf?
    //    var ratio = haulWeight / maxWeight;
    //    ratio = MathHelper.Clamp(ratio, 0, 1);
    //    return ratio;
    //}
}
