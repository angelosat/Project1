using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Attributes;

namespace Project1.Core.Stats;

sealed class StatResolver_DodgeChance : StatResolver
{
    const float _dMin = .05f, _dMax = .4f;

    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var dex = actor[AttributeDefOf.Dexterity];
        var d = _dMin + _dMax * dex / (dex + 100f);
        return d;
    }
}
