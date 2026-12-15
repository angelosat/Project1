using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Stats;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_HarvestSpeed : StatResolver<SkillDef>
{
    protected override float CalculateActorStat(StatDef statDef, SkillDef targetDef, Actor actor)
    {
        var skill = actor[targetDef];
        var final = skill / (skill + 100f);
        return final;
    }
}
