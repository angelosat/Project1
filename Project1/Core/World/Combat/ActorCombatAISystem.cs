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
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.World.Combat;

static class ActorCombatAISystem
{

    static bool CanFlee(Actor actor)
        => !actor.Effects.Any(EffectDefOf.Fled);

    static bool IsInDanger(Actor actor)
        => actor.Resources.GetPercentage(ResourceDefOf.Health) < actor[StatDefOf.RiskThreshold];// .5f;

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

    static internal bool IsConfident(Actor actor)
    {
        var health = actor.Resources.Get(ResourceDefOf.Health);
        return health.Percentage >= .9f;
    }

    static internal WorldActionData DecideNew(Actor actor, IEnumerable<Actor> targets)
    {
        var world = (StaticWorld)actor.World;
        //var session = world.Combat.Get(actor);
        //ArgumentNullException.ThrowIfNull(session);

        if (actor.IsIncapacitated)
            throw new Exception();

        var byReaction = targets.ToLookup(actor.IsEnemy);

        if (!CombatSystem.IsInCombat(actor))
        {
            var result = SmartEquipSystem.EvaluateEquipmentChangeNew(actor);
            if (result.ItemId != EntityRefId.Null)
                return new WorldActionData_Equip { Decision = result };
        }

        var defensiveActions = new List<(WorldActionData action, float score)>();

        if (IsInDanger(actor))
        {
            if (ConsumableSystem.CanUsePotion(actor) &&
                ConsumableSystem.FindInInventory(actor, ResourceDefOf.Health) is Entity item)
                //return new WorldActionData_Consume { ItemId = item.RefId };
                defensiveActions.Add((new WorldActionData_Consume { ItemId = item.RefId }, 100f));

            //if (SpellSystem.CanCastSpell(actor) &&
            //    SpellSystem.BestDefensiveSpell(actor, actor, out var spell))
                //return new WorldActionData_CastSpell { SpellDef = spell, TargetId = actor.RefId };

            if (CanFlee(actor))
                //return new WorldActionData_Default(WorldActionDefOf.Flee);
                defensiveActions.Add((new WorldActionData_Default(WorldActionDefOf.Flee), 100f));
        }

        var scored = defensiveActions.Union(DecideOffensive(actor, byReaction[true])).Union(DecideSupport(actor, byReaction[false]));

        return scored.MaxBy(result => result.score).action;
    }

    static IEnumerable<(WorldActionData action, float score)> DecideOffensive(Actor actor, Actor target)
    {
        foreach (var (spell, score) in SpellSystem.RankSpells(actor.Spellbook.Spells, target, SpellCategory.Offensive))
        {
            yield return (new WorldActionData_CastSpell
            {
                SpellDef = spell,
                TargetId = actor.RefId
            }, score);
        }
        yield return (new WorldActionData_Attack { TargetId = target.RefId }, 100f);
    }

    static IEnumerable<(WorldActionData action, float score)> DecideOffensive(Actor actor, IEnumerable<Actor> targets)
        => targets.SelectMany(t => DecideOffensive(actor, t));

    static IEnumerable<(WorldActionData action, float score)> DecideSupport(Actor actor, Actor target)
    {
        foreach (var (spell, score) in SpellSystem.RankSpells(actor.Spellbook.Spells, target, SpellCategory.Defensive))
        {
            yield return (new WorldActionData_CastSpell
            {
                SpellDef = spell,
                TargetId = actor.RefId
            }, score);
        }
    }

    static IEnumerable<(WorldActionData action, float score)> DecideSupport(Actor actor, IEnumerable<Actor> targets)
        => targets.SelectMany(t => DecideSupport(actor, t));
}
