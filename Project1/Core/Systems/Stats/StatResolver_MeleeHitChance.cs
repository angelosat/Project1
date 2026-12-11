using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Skills;
using Project1.Core.World.Combat;
using System;

namespace Project1.Core.Stats;

sealed class StatResolver_SwingSpeed : StatResolver
{
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        return base.CalculateActorStat(def, actor);
    }
}

sealed class StatResolver_MeleeCritChance : StatResolver
{
    const float _min = .05f, _fromSkill = .85f, _fromDex = 0.05f;
    const float _k = 20f;
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        // TODO just copy pasted from hit chance temporarily
        var skill = CombatSystem.GetWeaponSkill(actor);
        var meleeSkill = actor[skill];
        var dexterity = actor[AttributeDefOf.Dexterity];

        var s = (float)Math.Clamp(meleeSkill, 0, 100);
        s /= 100f;
        var d = Math.Max(0, dexterity);
        var h = _min + _fromSkill * s + _fromDex * s * d / (d + _k);
        return h;
    }
}

sealed class StatResolver_MeleeHitChance : StatResolver
{
    const float _min = .05f, _fromSkill = .85f, _fromDex = 0.05f;
    const float _k = 20f;
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        //var meleeSkill = actor.Skills.GetLevel(SkillDefOf.Melee);
        var skill = CombatSystem.GetWeaponSkill(actor);
        var meleeSkill = actor[skill];
        var dexterity = actor[AttributeDefOf.Dexterity];

        var s = (float)Math.Clamp(meleeSkill, 0, 100);
        s /= 100f;
        var d = Math.Max(0, dexterity);
        var h = _min + _fromSkill * s + _fromDex * s * d / (d + _k);
        return h;
    }
}

sealed class StatResolver_SpellHitChance : StatResolver
{
    const float _min = .05f, _fromAttribute = .9f;
    const float _k = 20f;
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        // TODO change this or the other
        var intelligence = actor[AttributeDefOf.Intelligence];
        var d = Math.Max(0, intelligence);
        var h = _min + _fromAttribute * d / (d + _k);
        return h;
    }
}

sealed class StatResolver_SpellCritChance : StatResolver
{
    const float _min = .05f, _fromAttribute = .9f;
    const float _k = 20f;
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        // TODO change this or the other
        var intelligence = actor[AttributeDefOf.Intelligence];
        var d = Math.Max(0, intelligence);
        var h = _min + _fromAttribute * d / (d + _k);
        return h;
    }
}
