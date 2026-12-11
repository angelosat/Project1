using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Tools;

namespace Project1.Core.Entities.Stats.Resolvers
{
    sealed class StatResolver_ActorWorkEffectiveness : StatResolver<ToolUseDef>
    {
        public StatResolver_ActorWorkEffectiveness(ToolUseDef toolUse)
        {
            ToolUse = toolUse;
        }

        public StatResolver_ActorWorkEffectiveness()
        {

        }
        readonly ToolUseDef ToolUse;
      
        public override float CalculateActorStat(StatDef def, Actor actor)
        {
            var skill = actor.Skills[(def.TargetDef as ToolUseDef).Skill];
            var fromGear = actor.Gear.GetModifier(def);
            var final = (skill.Level + fromGear) / (skill.Level + 100f);
            return final;
        }

        internal override string Format(StatDef def, Entity item)
        {
            return $"{ToolUse.LabelReadable} effectiveness";
        }

        protected override float CalculateActorStat(StatDef statDef, ToolUseDef targetDef, Actor actor)
        {
            var skill = actor.Skills[targetDef.Skill];
            var fromGear = actor.Gear.GetModifier(new StatKey(statDef, targetDef));
            var final = (skill.Level + fromGear) / (skill.Level + 100f);
            return final;
        }
    }
}
