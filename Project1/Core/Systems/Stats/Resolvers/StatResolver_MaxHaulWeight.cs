using Project1.Core.Attributes;
using Project1.Core.Entities.Actors;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_MaxHaulWeight : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        return actor.Attributes.GetLevel(AttributeDefOf.Strength);
    }
}
