using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Skills;
using System.Linq;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_ActorSkillBonus : StatResolver<SkillDef>
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        return 0;
    }
    internal override bool IsApplicable(StatDef statDef, ActorDnaDef actorDef)
    {
        var target = (SkillDef)statDef.TargetDef;
        return actorDef.Skills.Contains(target);
    }
    protected override bool IsApplicableInt(StatDef statDef, SkillDef targetDef, ActorDnaDef actorDef)
        => actorDef.Skills.Contains(targetDef);
    internal override string Format(StatDef def, Entity item)
    {
        return $"{def.TargetDef.LabelReadable} skill";
    }

    protected override float CalculateActorStat(StatDef statDef, SkillDef targetDef, Actor actor)
        => 0;
}
