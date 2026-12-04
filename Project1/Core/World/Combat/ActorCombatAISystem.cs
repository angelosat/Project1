using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Stats;
using Project1.Core.Systems;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Resources;
using Project1.Core.Towns.Services.Spells;
using Project1.Core.World.Actions;
using System;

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

            if (SpellSystem.CanCastSpell(actor) &&
                SpellSystem.BestDefensiveSpell(actor, actor, out var spell))
                return new WorldActionData_CastSpell(actor) { SpellDef = spell, TargetId = actor.RefId };

            if (CanFlee(actor))
                return new WorldActionData_Default(actor, WorldActionDefOf.Flee);
        }

        if (SpellSystem.CanCastSpell(actor) &&
            SpellSystem.BestOffensiveSpell(actor, target, out var spellOffensive))
            return new WorldActionData_CastSpell(actor) { SpellDef = spellOffensive, TargetId = target.RefId };

        return new WorldActionData_Attack(actor) { TargetId = target.RefId };
    }

    static internal bool IsConfident(Actor actor)
    {
        var health = actor.Resources.Get(ResourceDefOf.Health);
        return health.Percentage >= .9f;
    }

    static bool IsInDanger(Actor actor)
        => actor.Resources.GetPercentage(ResourceDefOf.Health) < actor.Stats.GetResolved(StatDefOf.RiskThreshold);// .5f;

    static bool CanFlee(Actor actor)
        => !actor.Effects.Any(EffectDefOf.Fled);
}
