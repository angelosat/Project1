using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Stats;
using Project1.Core.World.Combat;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Towns.Services.Spells;

[EnsureStaticCtorCall]
internal static class SpellSystem
{
    static SpellSystem()
    {
        Registry.WorldEventHooksClient.Register<ActorCastSpellEvent>(OnActorCastSpell);
        Registry.WorldEventHooksServer.Register<ActorCastSpellEvent>(OnActorCastSpell);
    }

    private static float CalculateScaleBonus(Actor actor, SpellDef spell)
        => actor[spell.School.Skill];

    static void ConsumeResource(Actor caster, SpellDef spell)
    {
        if (spell.Cost is { } cost)
            ResourcesSystem.RequestApplyDelta(caster, cost.Resource, -cost.Value, caster);
    }

    static bool RollHit(Actor caster, SpellDef spell)
    {
        var random = caster.World.Random;
        var toHit = caster[StatDefOf.SpellHitChance];
        var roll = random.Roll(toHit);
        return roll;
    }

    static bool RollCrit(Actor caster)
    {
        var random = caster.World.Random;
        var chance = caster[StatDefOf.SpellCritChance];
        var roll = random.Roll(chance);
        return roll;
    }

    private static void OnActorCastSpell(ActorCastSpellEvent e)
    {
        var world = e.World;
        if (!world.Net.IsServer)
            return;
        var caster = world.Resolve<Actor>(e.ActorId);
        var target = world.Resolve<Actor>(e.TargetId);
        var spell = e.SpellDef;

        if (!CanCastSpell(caster, spell))
            throw new InvalidOperationException(
                $"{caster} tried to cast unavailable spell {spell}"
                );
        var isHit = RollHit(caster, spell);
        if (spell.Category != SpellCategory.Offensive || isHit)
        {
            var isCrit = RollCrit(caster);
            ApplySpellEffects(caster, target, spell, caster[StatDefOf.SpellPowerBonus], isCrit);
        }
        world.Events.Post(new WorldSpellAttackEvent(world, e.ActorId, e.TargetId, spell, isHit ? AttackResultTypes.Hit : AttackResultTypes.Miss));

        ConsumeResource(caster, spell);
        TriggerCooldown(caster, spell);
    }

    static void TriggerCooldown(Actor caster, SpellDef spell)
    {
        var haste = 1f;
        if (spell.Cooldown is { } cooldown)
            caster.Spellbook.TriggerCooldown(spell, caster.World.CurrentTick + (int)(cooldown * haste));
    }

    static internal void ApplySpellEffects(Actor caster, Actor target, SpellDef spell, float scaleBonus, bool isCrit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(1f + scaleBonus);
        var world = (StaticWorld)target.World;
        if (isCrit)
            //scaleBonus *= 1.5f;
            //scaleBonus = (1f + scaleBonus) * 1.5f - 1f;
            scaleBonus += .5f;
        foreach (var spConfig in spell.EffectsNew)
        {
            world.Events.Post(new ActorEffectAppliedNewNewEvent(world,
                                                                target.RefId,
                                                                spConfig.Config,
                                                                spConfig.Schedule,
                                                                new EffectMetaData
                                                                {
                                                                    School = spell.School,
                                                                    ScaleBonus = scaleBonus,
                                                                    Source = caster.RefId,
                                                                    Spell = spell,
                                                                    ApplicationType = spConfig.Schedule.TickInterval > 0 ? EffectApplicationType.Periodic : EffectApplicationType.Direct,
                                                                    RandomSample = world.Random.NextSingle()
                                                                }));
        }
    }

    public static bool CanCastSpell(Actor actor)
        => true;

    public static bool CanCastSpell(Actor actor, SpellDef spell) =>
        (spell.Cost is not { } cost || actor.Resources.GetValue(cost.Resource) >= cost.Value) 
        && !actor.Spellbook.IsOnCooldown(spell);

    [Obsolete]
    static public int Score(Actor actor, EffectDef effect, Def target)
        => throw new Exception();

    static public float Score(Actor target, SpellDef spell)
        => spell.EffectsNew.Sum(e => e.Config.Score(target));

    internal static bool BestOffensiveSpell(Actor caster, Actor target, out SpellDef spell) =>
        //=> BestOffensiveSpell(caster.Spellbook.Spells, caster, target, out spell);
        BestSpell(caster, target, SpellCategory.Offensive, out spell);

    internal static bool BestOffensiveSpell(IEnumerable<SpellDef> spellbook, Actor caster, Actor target, out SpellDef spell)
    {
        spell = RankSpells(spellbook, caster, target, SpellCategory.Offensive)
                    .FirstOrDefault().spell;
        return spell is not null;
    }

    internal static bool BestDefensiveSpell(Actor caster, Actor target, out SpellDef spell) =>
        //=> BestDefensiveSpell(caster.Spellbook.Spells, caster, target, out spell);
        BestSpell(caster, target, SpellCategory.Defensive, out spell);

    internal static bool BestDefensiveSpell(IEnumerable<SpellDef> spellbook, Actor caster, Actor target, out SpellDef spell)
    {
        spell = RankSpells(spellbook, caster, target, SpellCategory.Defensive)
                    .FirstOrDefault().spell;
        return spell is not null;
    }

    internal static bool BestSpell(Actor caster, Actor target, SpellCategory category, out SpellDef spell) =>
        BestSpell(caster.Spellbook.Spells, caster, target, category, out spell);

    internal static bool BestSpell(IEnumerable<SpellDef> spells, Actor caster, Actor target, SpellCategory category, out SpellDef spell)
    {
        spell = RankSpells(spells,//.Where(s => CanCastSpell(caster, s)),
                           caster,
                           target,
                           category)
            .FirstOrDefault().spell;
        return spell is not null;
    }

    internal static IOrderedEnumerable<(SpellDef spell, float score)> RankSpells(IEnumerable<SpellDef> spellbook, Actor caster, Actor target, SpellCategory category) =>
        spellbook.Where(s => s.Category == category && CanCastSpell(caster, s))
                 .Select(s => (spell: s, score: Score(target, s)))
                 .OrderByDescending(r => r.score);

    internal static IOrderedEnumerable<(SpellDef spell, float score)> RankSpells(IEnumerable<SpellDef> spellbook, Actor target, SpellCategory category) =>
        spellbook.Where(s => s.Category == category)
                 .Select(s => (spell: s, score: Score(target, s)))
                 .OrderByDescending(r => r.score);

    internal static IOrderedEnumerable<(SpellDef spell, float score)> RankSpells(Actor actor, Actor target, SpellCategory category) =>
    actor.Spellbook.Spells.Where(s => s.Category == category && CanCastSpell(actor, s))
             .Select(s => (spell: s, score: Score(target, s)))
             .OrderByDescending(r => r.score);

    extension(Actor caster)
    {
        public void Cast(SpellDef spell, InteractionTarget target)
        {
            switch (spell.TargetType)
            {
                case TargetType.Null:
                    break;
                case TargetType.Entity:
                    caster.World.Events.Post(new ActorCastSpellEvent((StaticWorld)caster.World, caster.RefId, target.Entity.RefId, spell));
                    break;
                case TargetType.Slot:
                    break;
                case TargetType.BlockEntitySlot:
                    break;
                case TargetType.Cell:
                    break;
                case TargetType.Direction:
                    break;
                case TargetType.BlockEntity:
                    break;
                default:
                    break;
            }
        }
    }
}
