using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Factions;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Stats;
using Project1.Core.Towns.Services.Spells;
using Project1.Core.World.Actions;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.World.Combat;

static class ActorCombatAISystem
{

    static bool CanFlee(Actor actor)
        => !actor.Effects.Any(EffectDefOf.Fled);

    static float DangerFactor(Actor actor)
    {
        var healthPerc = actor.Resources.GetPercentage(ResourceDefOf.Health);
        var riskThreshold = actor[StatDefOf.RiskThreshold];
        if (healthPerc >= riskThreshold)
            return 0f;
        var factor = (riskThreshold - healthPerc) / riskThreshold;
        return factor;
    }

    static IEnumerable<(WorldActionData action, float score)> DecideOffensive(Actor actor, Actor target)
    {
        if (target.IsIncapacitated)
            yield break; // TODO or return a loot action here?
        foreach (var (spell, score) in SpellSystem.RankSpells(actor, target, SpellCategory.Offensive))
        {
            if (score <= 0)
                continue;
            yield return (new WorldActionData_CastSpell
            {
                SpellDef = spell,
                TargetId = target.RefId
            }, score);
        }
        yield return (new WorldActionData_Attack { TargetId = target.RefId }, 100f);
    }

    static IEnumerable<(WorldActionData action, float score)> DecideOffensive(Actor actor, IEnumerable<Actor> targets)
        => targets.SelectMany(t => DecideOffensive(actor, t));

    static IEnumerable<(WorldActionData action, float score)> DecideSupport(Actor actor, Actor target)
    {
        foreach (var (spell, score) in SpellSystem.RankSpells(actor, target, SpellCategory.Defensive))
        {
            if (score <= 0)
                continue;
            yield return (new WorldActionData_CastSpell
            {
                SpellDef = spell,
                TargetId = target.RefId
            }, score);
        }
    }

    static IEnumerable<(WorldActionData action, float score)> DecideSupport(Actor actor, IEnumerable<Actor> targets)
        => targets.SelectMany(t => DecideSupport(actor, t));

    static bool IsInDanger(Actor actor)
        => actor.Resources.GetPercentage(ResourceDefOf.Health) < actor[StatDefOf.RiskThreshold];// .5f;

    static bool ShouldFlee(Actor actor)
    {
        if (actor.Effects.Any(EffectDefOf.Fled))
            return false;
        var danger = DangerFactor(actor);
        var roll = actor.World.Random.Roll(danger);
        return roll;
    }

    static IEnumerable<(WorldActionData action, float score)> TryPotion(Actor actor, float modifier)
    {
        var potionBySpell = actor.Inventory.Where(i => i.Profile == ConsumableDefOf.Potion).GroupBy(p => p.Consumable.Spell);// ..Select(p => (potion: p, spell: p.Consumable.Spell));
        foreach (var spell in potionBySpell)
        {
            var spellScore = SpellSystem.Score(actor, spell.Key) * modifier;
            var potion = spell.First();
            yield return ((new WorldActionData_Consume { ItemId = potion.RefId }, spellScore));
        }
    }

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
                return new WorldActionData_Equip { Decision = result };
        }

        if (IsInDanger(actor))
        {
            if (ConsumableSystem.CanUsePotion(actor) &&
                ConsumableSystem.FindInInventory(actor, ResourceDefOf.Health) is Entity item)
                return new WorldActionData_Consume { ItemId = item.RefId };

            if (SpellSystem.CanCastSpell(actor) &&
                SpellSystem.BestDefensiveSpell(actor, actor, out var spell))
                return new WorldActionData_CastSpell { SpellDef = spell, TargetId = actor.RefId };

            if (CanFlee(actor))
                return new WorldActionData_Default(WorldActionDefOf.Flee);
        }

        if (SpellSystem.CanCastSpell(actor) &&
            SpellSystem.BestOffensiveSpell(actor, target, out var spellOffensive))
            return new WorldActionData_CastSpell { SpellDef = spellOffensive, TargetId = target.RefId };

        return new WorldActionData_Attack { TargetId = target.RefId };
    }

    static internal WorldActionData? DecideNew(Actor actor, IEnumerable<Actor> targets)
    {
        var world = (StaticWorld)actor.World;

        if (actor.IsIncapacitated)
            throw new Exception();

        if (!CombatSystem.IsInCombat(actor))
        {
            var result = SmartEquipSystem.EvaluateEquipmentChangeNew(actor);
            if (result.ItemId != EntityRefId.Null)
                return new WorldActionData_Equip { Decision = result };
        }
        var danger = DangerFactor(actor);
        var random = actor.World.Random;

        if (!targets.Any())
            return null;

        var byReaction = targets.ToLookup(actor.IsEnemy);
        if (random.Roll(danger))
        {
            var defensiveActions = new List<(WorldActionData action, float score)>();

            if (ConsumableSystem.CanUsePotion(actor))
                defensiveActions.AddRange(TryPotion(actor, 1));// dangerFactor));

            defensiveActions.AddRange(DecideSupport(actor, actor));//.Select(r => (r.action, r.score * dangerFactor)));

            if (defensiveActions.Count > 0)
                return defensiveActions.MaxBy(result => result.score).action;
            else if (CanFlee(actor))
                return new WorldActionData_Default(WorldActionDefOf.Flee);
        }
        //var scored = defensiveActions.Union(DecideOffensive(actor, byReaction[true])).Union(DecideSupport(actor, byReaction[false]));
        var scored = DecideOffensive(actor, byReaction[true]).Union(DecideSupport(actor, byReaction[false]));
        if (!scored.Any())
            return null;
        return scored.MaxBy(result => result.score).action;
    }

    static internal bool IsConfident(Actor actor)
    {
        var health = actor.Resources.Get(ResourceDefOf.Health);
        return health.Percentage >= .9f;
    }
}
