using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Personality;

namespace Project1.Core.Systems.Resources;

internal class StatResolver_Patience : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var patience = actor[TraitDefOf.Patience];
        return 100 + patience / 2f;
    }

    //public override float CalculateActorStat(StatKey key, Actor actor)
    //{
    //    var patience = actor[TraitDefOf.Patience];
    //    return 100 + patience / 2f;
    //}
}
