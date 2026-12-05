using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Personality;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_MoodChangeRate : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var resilience = actor[TraitDefOf.Resilience];
        var value = 1 + resilience * .5f;
        return value;
    }
}
