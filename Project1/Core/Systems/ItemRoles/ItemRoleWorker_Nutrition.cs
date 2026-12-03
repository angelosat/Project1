using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Needs;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Nutrition : ItemRoleWorker<ItemRoleWorker_Nutrition.Key>
{
    internal sealed record Key() : ItemRoleKey(ItemRoleDefOf.Nutrition)
    {
        protected override void WriteInt(IDataWriter w) { }

        internal static ItemRoleKey Create(IDataReader r) => new Key();
    }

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

    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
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

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        var value = HungerUtility.GetNutrition(actor, item) * item.StackMax;
        if(value == 0) yield break;
        yield return (new Key(), value);
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.Create(r);

    
}
