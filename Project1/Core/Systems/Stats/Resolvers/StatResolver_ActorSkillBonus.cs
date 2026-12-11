using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Stats;
using System.Diagnostics;
using System.Linq;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_HarvestSpeed : StatResolver<MaterialTypeDef>
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        throw new UnreachableException();
    }

    protected override float CalculateActorStat(StatDef statDef, MaterialTypeDef targetDef, Actor actor)
    {
        var skill = actor[targetDef.GatheringSkill];
        var final = skill / (skill + 100f);
        return final;
    }
}

sealed class StatResolver_ActorSkillBonus : StatResolver<SkillDef>
{

    public StatResolver_ActorSkillBonus(SkillDef target)
    {
        Target = target;
    }

    public StatResolver_ActorSkillBonus()
    {

    }

    readonly SkillDef Target;


    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        return 0;
    }
    internal override bool IsApplicable(StatDef statDef, ActorDnaDef actorDef)
    {
        var target = (SkillDef)statDef.TargetDef;
        return actorDef.Skills.Contains(target);
    }
    internal override string Format(StatDef def, Entity item)
    {
        return $"{def.TargetDef.LabelReadable} skill";
    }

    protected override float CalculateActorStat(StatDef statDef, SkillDef targetDef, Actor actor)
        => 0;
}
