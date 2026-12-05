using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Attributes;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_MaxHaulWeight : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        return actor[AttributeDefOf.Strength];
    }
}
