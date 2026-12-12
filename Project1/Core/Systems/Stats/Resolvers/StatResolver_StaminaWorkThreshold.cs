using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Personality;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_StaminaWorkThreshold : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var staminaBaseThreshold = .25f; //placeholder?
        var stamina = actor.GetResource(ResourceDefOf.Stamina);
        staminaBaseThreshold = stamina.GetThresholdValue(0);
        var activity1 = actor[TraitDefOf.Drive];
        var num = activity1 * staminaBaseThreshold * .5f;
        var threshold = staminaBaseThreshold - num;
        return threshold;
    }
}

sealed class StatResolver_RiskThreshold : StatResolver
{
    private readonly float _min = .1f;

    private readonly float _max = .9f;

    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var caution = actor[TraitDefOf.Caution] / 100f; //[-100,100] range
        var threshold = .5f + caution * (_max - _min) / 2f;
        return threshold;
    }
}

sealed class StatResolver_AvoidAmbush : StatResolver
{
    private readonly float _min = .1f;

    private readonly float _max = .9f;

    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var caution = actor[TraitDefOf.Caution];
        var perception = actor[AttributeDefOf.Perception];
        var threshold = _min + (_max - _min) * (caution * perception / (perception + 100f));
        return threshold;
    }
}

sealed class StatResolver_DisarmTram : StatResolver
{
    private readonly float _min = .1f;

    private readonly float _max = .9f;

    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var perception = actor[AttributeDefOf.Perception];
        var scouting = actor[SkillDefOf.DisarmTraps];
        var caution = actor[TraitDefOf.Caution];

        var perceptionFactor = perception / (perception + 20f);
        var skillFactor = scouting / (scouting + 20f);
        var personalityFactor = 1f + caution * 0.1f;

        return _min + (_max - _min)
             * perceptionFactor
             * (0.5f + 0.5f * skillFactor)
             * personalityFactor;
    }
}

sealed class StatResolver_FleeChance : StatResolver
{
    private readonly float _min = .1f;

    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var dex = actor[AttributeDefOf.Dexterity];
        var intl = actor[AttributeDefOf.Intelligence];
        var final = _min + (1 - _min) * (dex + intl) / (dex + intl + 200f);
        return final;
    }
}
