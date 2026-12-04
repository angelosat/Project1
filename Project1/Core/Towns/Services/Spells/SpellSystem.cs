using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Stats;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Core.World.Combat;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;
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
        => actor.Skills.GetLevel(spell.School.Skill) / 100f;

    static void ConsumeResource(Actor caster, SpellDef spell)
    {
        if (spell.Cost is { } cost)
            ResourcesSystem.RequestApplyDelta(caster, cost.Resource, -cost.Value, caster);
    }

    static bool IsHit(Actor caster, SpellDef spell)
    {
        var random = caster.World.Random;
        var toHit = caster.Stats.GetResolved(StatDefOf.SpellHitChance);
        var roll = random.Roll(toHit);
        return roll;
    }

    static bool RollCrit(Actor caster)
    {
        var random = caster.World.Random;
        var chance = 100 * caster.Stats.GetResolved(StatDefOf.SpellCritChance);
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
        var isHit = IsHit(caster, spell);
        if (spell.Category != SpellCategory.Offensive || isHit)
        {
            ApplySpellEffects(caster, target, spell, caster.Stats.GetResolved(StatDefOf.SpellPowerBonus));
        }
        world.Events.Post(new WorldSpellAttackEvent(world, e.ActorId, e.TargetId, spell, isHit ? AttackResultTypes.Hit : AttackResultTypes.Miss));
        // TODO report spell miss

        ConsumeResource(caster, spell);
        TriggerCooldown(caster, spell);
    }

    static void TriggerCooldown(Actor caster, SpellDef spell)
    {
        var haste = 1f;
        if (spell.Cooldown is { } cooldown)
            caster.Spellbook.TriggerCooldown(spell, caster.World.CurrentTick + (int)(cooldown * haste));
    }

    static internal void ApplySpellEffects(Actor caster, Actor target, SpellDef spell, float scaleBonus)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(1f + scaleBonus);
        var world = (StaticWorld)target.World;
        var isCrit = RollCrit(caster);
        if (isCrit)
            scaleBonus *= 1.5f;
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
        (spell.Cost is not { } cost || actor.Resources.GetValue(cost.Resource) >= cost.Value) &&
        !actor.Spellbook.IsOnCooldown(spell);

    [Obsolete]
    static public int Score(Actor actor, EffectDef effect, Def target)
        => throw new Exception();

    static public float Score(Actor caster, Actor target, SpellDef spell)
        => spell.EffectsNew.Sum(e => e.Config.Score(target));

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
