using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_ActorUnarmedWorkAmount : StatResolver<ToolUseUnarmedDef>
{
    //readonly ToolUseDef ToolUse;

    //public StatResolver_ActorUnarmedWorkAmount(ToolUseDef toolUse)
    //{
    //    this.ToolUse = toolUse;
    //}

    //public StatResolver_ActorUnarmedWorkAmount()
    //{

    //}
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var toolUseUnarmed = (ToolUseUnarmedDef)def.TargetDef;
        var toolUse = toolUseUnarmed.Source;
        var skill = actor.Skills[toolUse.Skill];
        return skill.Level * .01f;
    }

    protected override float CalculateActorStat(StatDef statDef, ToolUseUnarmedDef targetDef, Actor actor)
    {
        var toolUse = targetDef.Source;
        var skill = actor[toolUse.Skill];
        return skill * .01f;
    }

    internal override string Format(StatDef def, Entity item)
    {
        var toolUseUnarmed = (ToolUseUnarmedDef)def.TargetDef;
        var toolUse = toolUseUnarmed.Source;
        return $"Unarmed {toolUse.LabelReadable}";
    }
}
