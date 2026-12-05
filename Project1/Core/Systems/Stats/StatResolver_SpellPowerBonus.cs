using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Attributes;

namespace Project1.Core.Stats;

internal class StatResolver_SpellPowerBonus : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var intellect = actor.Attributes.Get(AttributeDefOf.Intelligence);
        var multiplier = intellect / (intellect + 100f);
        return multiplier;
    }
}