using Project1.Core.AI.Personality;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Resources;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_StaminaWorkThreshold : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var staminaBaseThreshold = .25f; //placeholder?
        var stamina = actor.GetResource(ResourceDefOf.Stamina);
        staminaBaseThreshold = stamina.GetThresholdValue(0);
        var activity1 = actor.GetTrait(TraitDefOf.Drive).Normalized;
        var num = activity1 * staminaBaseThreshold * .5f;
        var threshold = staminaBaseThreshold - num;
        return threshold;
    }
}
