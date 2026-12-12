using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_ActorUnarmedWorkAmount : StatResolver<ToolUseDef>
{
    protected override float CalculateActorStat(StatDef statDef, ToolUseDef targetDef, Actor actor)
    {
        return 0f;
        var skill = actor[targetDef.Skill];
        return skill * .01f;
    }
}
