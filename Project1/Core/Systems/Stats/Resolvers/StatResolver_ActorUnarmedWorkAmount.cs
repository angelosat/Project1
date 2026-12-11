using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;

namespace Project1.Core.Entities.Stats.Resolvers;

//sealed class StatResolver_ActorUnarmedWorkAmount : StatResolver<ToolUseUnarmedDef>
sealed class StatResolver_ActorUnarmedWorkAmount : StatResolver<ToolUseDef>
{
    //public override float CalculateActorStat(StatDef def, Actor actor)
    //{
    //    var toolUseUnarmed = (ToolUseUnarmedDef)def.TargetDef;
    //    var toolUse = toolUseUnarmed.Source;
    //    var skill = actor.Skills[toolUse.Skill];
    //    return skill.Level * .01f;
    //}

    protected override float CalculateActorStat(StatDef statDef, ToolUseDef targetDef, Actor actor)
    {
        var skill = actor[targetDef.Skill];
        return skill * .01f;
    }

    //internal override string Format(StatDef def, Entity item)
    //{
    //    var toolUseUnarmed = (ToolUseUnarmedDef)def.TargetDef;
    //    var toolUse = toolUseUnarmed.Source;
    //    return $"Unarmed {toolUse.LabelReadable}";
    //}
}
