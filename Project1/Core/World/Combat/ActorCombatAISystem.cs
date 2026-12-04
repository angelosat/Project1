using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Stats;
using Project1.Core.Systems;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Core.Towns.Services.Spells;
using Project1.Core.World.Actions;
using System;
using System.Linq;

#nullable enable

namespace Project1.Core.World.Combat;

static class ActorCombatAISystem
{
    static internal WorldActionData Decide(Actor actor, Actor target)
    {
        var world = (StaticWorld)actor.World;
        var session = world.Combat.Get(actor);
        ArgumentNullException.ThrowIfNull(session);

        if (actor.IsIncapacitated)
            throw new Exception();

        if (session.IsUnstarted)
        {
            var result = SmartEquipSystem.EvaluateEquipmentChangeNew(actor);
            if (result.ItemId != EntityRefId.Null)
                return new WorldActionData_Equip(actor) { Decision = result };
        }

        if (IsInDanger(actor))
        {
            if (ConsumableSystem.CanUsePotion(actor) &&
               ConsumableSystem.FindInInventory(actor, ResourceDefOf.Health) is Entity item)
                return new WorldActionData_Consume(actor) { ItemId = item.RefId };

            if (SpellSystem.CanCastSpell(actor))
            {
                //if (MagicSystem.TryConsiderSpellByEffect(actor, EffectDefOf.ResourceDelta, ResourceDefOf.Health, out var spell))
                //    return new WorldActionData_CastSpell(actor) { SpellDef = spell, TargetId = actor.RefId };
                if(TryDefensiveSpell(actor, out var spell))
                    return new WorldActionData_CastSpell(actor) { SpellDef = spell, TargetId = actor.RefId };
            }
        }

        if (CanFlee(actor))
        {
            var healthThreshold = actor.Stats.GetResolved(StatDefOf.FleeThreshold);// .5f;
            var health = actor.Resources.Get(ResourceDefOf.Health);
            var healthPerc = health.Percentage;
            if (healthPerc < healthThreshold)
                return new WorldActionData_Default(actor, WorldActionDefOf.Flee);
        }

        if (SpellSystem.CanCastSpell(actor) &&
               //MagicSystem.ConsiderOffensiveSpell(actor, target) is SpellDef spellOffensive)
               TryOffensiveSpell(actor, target, out var spellOffensive))
            return new WorldActionData_CastSpell(actor) { SpellDef = spellOffensive, TargetId = target.RefId };

        return new WorldActionData_Attack(actor) { TargetId = target.RefId };
    }

    static bool TryOffensiveSpell(Actor caster, Actor target, out SpellDef spell)
    {
        spell = caster.Spellbook.Spells
            .Where(s => s.Category == SpellCategory.Offensive && SpellSystem.CanCastSpell(caster, s))
            .Select(s => (spell: s, score: SpellSystem.Score(caster, target, s)))
            .OrderByDescending(r => r.score)
            .FirstOrDefault().spell;
        return spell is not null;
    }

    static bool TryDefensiveSpell(Actor caster, out SpellDef spell)
    {
        spell = caster.Spellbook.Spells
            .Where(s => s.Category == SpellCategory.Defensive && SpellSystem.CanCastSpell(caster, s))
            .Select(s => (spell: s, score: SpellSystem.Score(caster, caster, s)))
            .OrderByDescending(r => r.score)
            .FirstOrDefault().spell;
        return spell is not null;
    }

    static internal bool IsConfident(Actor actor)
    {
        var health = actor.Resources.Get(ResourceDefOf.Health);
        return health.Percentage >= .9f;
    }

    static bool IsInDanger(Actor actor)
        => actor.Resources.Get(ResourceDefOf.Health).Percentage < .5f;

    static bool CanFlee(Actor actor)
        => !actor.Effects.Any(EffectDefOf.Fled);
}
