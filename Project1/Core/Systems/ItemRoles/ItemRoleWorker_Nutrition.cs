using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Needs;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Nutrition : ItemRoleWorker
{
    sealed record Key() : ItemRoleKey(ItemRoleDefOf.Nutrition);

    public override int GetSituationalScore(Actor actor, Entity item)
    {
        if (item.Def != ItemDefOf.Ingredient)
            return -100;
        if (!((ActorDnaDef)actor.Profile).Diet.Contains(item.PrimaryMaterial.Type))
            return -100;
        if (actor.Needs.GetPercentage(NeedDefOf.Hunger) > .9f)
            return -100;
        var nutrition = HungerUtility.GetNutrition(actor, item.PrimaryMaterial);
        if (nutrition <= 0)
            return -100;
        var needDeficit = actor.Needs.GetDeficit(NeedDefOf.Hunger);
        return nutrition * needDeficit;
    }

    public override int GetInventoryScore(Actor actor, Entity item)
        => HungerUtility.GetNutrition(actor, item) * item.StackMax;

    internal override IEnumerable<(ItemRoleKey identity, float score)> GetRoleScores(Actor actor, Entity item)
    {
        var value = HungerUtility.GetNutrition(actor, item) * item.StackMax;
        if(value == 0) yield break;
        yield return (new Key(), value);
    }
}
