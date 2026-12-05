using Project1.Core.Attributes;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Personality;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_MoveSpeed : StatResolver
{
    const float
        DexterityMultiplier = .05f,
        TraitMultiplier = .05f;

    //public override float CalculateItemStat(Entity item)
    //{
    //    var material = item.PrimaryMaterial;
    //    var densityMod = 1 + DensityMultiplier * (1 - material.Density / DensityReference);
    //    var craftsmanshipBonus = item.ToolComponent.Craftsmanship.Tier;
    //    var final = 100f * densityMod + craftsmanshipBonus;
    //    return final;
    //}

    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var fromGear = actor.Gear.GetMoveSpeed();
        //if (fromGear == 0) 
        //    fromGear = 1f;
        var dex = actor.Attributes.GetLevel(AttributeDefOf.Dexterity);
        //var fromDex = dex * DexterityMultiplier;
        var fromDex = DexterityMultiplier * dex / (dex + 20f);
        var trait = actor.Personality.GetNormalizedSigned(TraitDefOf.Activity);
        var fromTrait = trait * TraitMultiplier;
        return fromGear + fromDex + fromTrait;
    }

    internal override string Format(StatDef def, Entity item)
    {
        return $"+{base.Format(def, item)}";
    }
}
