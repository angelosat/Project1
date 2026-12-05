using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Skills;
using Project1.Core.World.Combat;

namespace Project1.Core.Systems.Stats;

sealed class StatResolver_ParryChance : StatResolver
{
    const float _pMin = .05f, _pMax = .35f;
    const float _k = 50f;
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var skill = CombatSystem.GetWeaponSkill(actor);
        var level = actor[skill];
        var p = _pMin + _pMax * level / (level + _k);
        return p;
    }
}
