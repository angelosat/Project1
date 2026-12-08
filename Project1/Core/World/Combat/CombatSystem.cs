using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Encounters;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Stats;
using Project1.Core.Systems.Tools;
using Project1.Core.World.Actions;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Project1.Core.World.Combat;

internal record struct KillingBlowEvent(StaticWorld World, EntityRefId SourceId, EntityRefId TargetId) : IWorldEvent;

public enum CombatEndReason { Flee, ParticipantIncapacitated }

[EnsureStaticCtorCall]
internal static class CombatSystem
{
    static readonly GearSlotDef[] AttackTargets;
    static readonly Dictionary<DamageDef, DamageResistanceDef> DamageToResistanceDefs;
    internal static readonly float DamageVariance = .05f;

    static CombatSystem()
    {
        DamageToResistanceDefs = Def.Get<DamageResistanceDef>().ToDictionary(r => r.Source, r => r);
        AttackTargets = [.. Def.Get<GearSlotDef>().Where(s => s.AttackTargetWeight > 0)];

        Registry.WorldEventHooksClient.Register<WorldMeleeAttackEvent>(IncrementTrackingStats);
        Registry.WorldEventHooksServer.Register<WorldMeleeAttackEvent>(IncrementTrackingStats);

        Registry.WorldRegister<ResourceDepletedEvent>(OnResourceDepleted);
    }

    static bool IsHit(Actor caster, SpellDef spell, Random random)
    {
        var toHit = caster[StatDefOf.SpellHitChance];
        var roll = random.Roll(toHit);
        return roll;
    }

    private static void OnActorCastSpell(ActorCastSpellEvent e)
    {
        var world = e.World;
        if (!world.Net.IsServer)
            return;
        var actor = world.Resolve<Actor>(e.ActorId);
        if (!world.Combat.TryGet(actor, out var session))
            return;
        var spell = e.SpellDef;
        switch (spell.Category)
        {
            case SpellCategory.Neutral:
            case SpellCategory.Defensive:
                //SpellSuccess(actor, actor, spell);
                break;

            case SpellCategory.Offensive:
                var target = world.Resolve<Actor>(e.TargetId);
                ResolveMagicHit(actor, target, spell);
                break;

            default:
                throw new UnreachableException();
        }
    }

    private static void OnResourceDepleted(ResourceDepletedEvent e)
    {
        if (e.Resource != ResourceDefOf.Health)
            return;
        if (e.SourceId != e.EntityId && e.World.ResolveOrNull<Actor>(e.SourceId) is Actor actor)
            e.World.Events.Post(new KillingBlowEvent(e.World, e.SourceId, e.EntityId));
    }

    private static void OnWorldCombatFlee(WorldCombatFleeEvent e)
    {
        if (!e.Success)
            return;
        var world = e.World;
        var actor = world.Resolve<Actor>(e.ActorId);
        var session = world.Combat.Get(e.ActorId);
        var other = session.GetOther(actor);
        //world.Actions.Interrupt(other);
        WorldActionSystem.Interrupt(other);
        session.MarkResolved();
    }

    internal static void AttemptFlee(Actor actor)
    {
        var world = (StaticWorld)actor.World;
        EffectsSystem.RequestEffectApplication(actor,
                                               new EffectConfig_Flee(),
                                               EffectSchedule.Timed(Ticks.FromMinutes(30), 1));

        var fleeChance = actor[StatDefOf.FleeChance];
        var success = world.Random.Roll(fleeChance);
        //success = false;
        if (!success)
        {
            world.Events.Post(new WorldCombatFleeEvent(world, actor.RefId, false));
            return;
        }

        world.Events.Post(new WorldCombatFleeEvent(world, actor.RefId, true));
    }

    internal static bool AvoidedCombat(Actor actor) =>
        actor.World.Random.Roll(actor[StatDefOf.AvoidAmbush]);

    internal static void IncrementTrackingStats(WorldMeleeAttackEvent e)
    {
        if (e.Result.Damage.Value == 0)
            return;
        var world = e.World;
        var attacker = world.Resolve<Actor>(e.AttackerId);
        if (attacker[GearSlotDefOf.Mainhand] is Entity weapon)
            weapon.ToolComponent.OnAttackLanded(e.Result.Damage.Value);
        //var combat = world.Combat.Get(e.AttackerId);
        //var defender = combat.GetOther(attacker);
        var defender = world.Resolve<Actor>(e.TargetId);
        var slotDef = e.Result.BodyPart;
        if (slotDef is null)
            return;
        if (defender[slotDef] is Entity gear)
            gear.ToolComponent.OnAttackLanded(e.Result.DamagePrevented);
    }

    internal static float ResolveMagicHit(Actor caster, Actor target, SpellDef spell)
    {
        var tick = caster.World.CurrentTick;
        var attackerId = caster.RefId;
        var world = (StaticWorld)caster.World;

        //var toHit = (int)caster.Stats.GetFinal(StatDefOf.SpellHitChance);
        //toHit = 100;
        //var random = world.Random;
        //if (!random.Roll100(toHit))
        //    return;// new(tick, attackerId, AttackResultTypes.Miss, DamageInfo.Empty, 0, null);
        if (!IsHit(caster, spell, world.Random))
            return 0;

        // TODO create spell crit chance stat
        //var toCrit = (int)caster.Stats.GetFinal(StatDefOf.CriticalChance);
        //var isCrit = random.Roll100((int)toCrit);

        var damageType = spell.School.DamageType;

        var resistandeDef = DamageToResistanceDefs[damageType];
        var resistanceStat = StatSystem.GetDerivedStat(resistandeDef);
        var resistance = target[resistanceStat];

        var multiplier = 1f;// isCrit ? 1.5f : 1f;

        var finalMagnitudeMultiplier = multiplier * (1f - resistance);
        return finalMagnitudeMultiplier;
        // TODO hit chance should only be the deciding factor on whether the spell casts at all
        // TODO and the final magnitude should be calculated by the spell effect itself on application
        //SpellSystem.SpellSuccess(caster, target, spell); 
    }

    internal static MeleeAttackResult ResolveMeleeHit(Actor attacker, Actor defender)
    {
        var tick = attacker.World.CurrentTick;
        var attackerId = attacker.RefId;

        var toHit = attacker[StatDefOf.MeleeHitChance];
        toHit = 1f;
        var random = attacker.World.Random;
        if (!random.Roll(toHit))
            return new(tick, attackerId, AttackResultTypes.Miss, DamageInfo.Empty, 0, null);

        var dodge = defender[StatDefOf.DodgeChance];
        if (random.Roll(dodge))
            return new(tick, attackerId, AttackResultTypes.Dodge, DamageInfo.Empty, 0, null);

        var parry = defender[StatDefOf.ParryChance];
        if (random.Roll(parry))
            return new(tick, attackerId, AttackResultTypes.Parry, DamageInfo.Empty, 0, null);

        var toCrit = attacker[StatDefOf.CriticalChance];
        var isCrit = random.Roll(toCrit);

        var (damageValue, damageType) = GetAttackDamage(attacker);
        //damageValue = 30;

        var bodyPartTargetDef = AttackTargets.SelectRandomWeighted(random, s => s.AttackTargetWeight); // TODO make bodypart selection weighted
        var bodyPartGear = defender[bodyPartTargetDef];
        float armor = bodyPartGear?.ToolComponent.Armor ?? 0f;

        var resistandeDef = DamageToResistanceDefs[damageType];
        var resistanceStat = StatSystem.GetDerivedStat(resistandeDef);
        var resistance = defender[resistanceStat];

        var multiplier = isCrit ? 1.5f : 1f;

        var rawValue = damageValue * multiplier;
        var finalValue = rawValue * 100f / (100f + armor);

        var finalDamage = new DamageInfo((int)finalValue, damageType);

        var preventedDamage = rawValue - finalDamage.Value;

        return new(tick, attackerId, isCrit ? AttackResultTypes.Critical : AttackResultTypes.Hit, finalDamage, rawValue, bodyPartTargetDef);
    }

    static public (int value, DamageDef damage) GetAttackDamage(Actor actor)
    {
        var gear = actor.Gear;
        var weapon = gear.Weapon;
        if (weapon is null)
            return ((int)actor[StatDefOf.Unarmed], DamageDefOf.Blunt);
        var value = actor[StatDefOf.Damage];
        var sample = actor.World.Random.NextSingle();
        var varianceMultiplier = 1f + DamageVariance * (sample - .5f);
        var final = (int)MathF.Round(value * varianceMultiplier, MidpointRounding.AwayFromZero);
        var profile = (GearProfileDef)weapon.Profile;
        ArgumentNullException.ThrowIfNull(profile.Damage);
        var type = profile.Damage;
        return (final, type);
    }

    static public SkillDef GetWeaponSkill(Actor actor)
        => actor.Gear.Weapon?.GetProfile<GearProfileDef>()?.WeaponSkill ?? SkillDefOf.Unarmed;

    public static bool IsInCombat(Actor actor)
        => EncounterSystem.IsInCombat(actor);

    static public void PerformMeleeAttack(Actor attacker, Actor defender)
    {
        if (!attacker.Net.IsServer)
            return;

        var world = (StaticWorld)attacker.World;

        if (!world.Combat.TryGet(attacker, out var runtime))
            world.Combat.Engage(attacker, defender);

        //if (runtime.GetOther(attacker) != defender)
        //    throw new InvalidOperationException(
        //        $"Actor mismatch for existing combat runtime."
        //        );

        var result = ResolveMeleeHit(attacker, defender);

        switch (result.Type)
        {
            case AttackResultTypes.Miss:
                if (GetWeaponSkill(attacker) is SkillDef skill)
                    attacker.Skills.ApplyXp(skill, 1);
                break;
            case AttackResultTypes.Dodge:
            case AttackResultTypes.Parry:
                break;
            case AttackResultTypes.Critical:
            case AttackResultTypes.Hit:
                var damage = result.Damage;
                //defender.Resources.ApplyDelta(ResourceDefOf.Health, -damage.Value);
                ResourcesSystem.RequestApplyDelta(defender, ResourceDefOf.Health, -damage.Value, attacker);
                // TODO let the world comp detect if a participant is incapacitated and mark it itself
                //if (defender.IsIncapacitated)
                //    runtime.MarkResolved();
                break;
            default:
                throw new UnreachableException();
        }
        $"{attacker} {result.Type} {defender} {result.Damage}".ToConsole();
        world.Events.Post(new WorldMeleeAttackEvent(world, attacker.RefId, defender.RefId, result));
        // TODO let the world comp listen WorldMeleeAttackEvent and record it in the combat session
        //runtime.Record(result);
    }

    static public void PerformMeleeAttackNew(Actor attacker, Actor defender)
    {
        if (!attacker.Net.IsServer)
            throw new Exception();

        var result = ResolveMeleeHit(attacker, defender);

        switch (result.Type)
        {
            case AttackResultTypes.Miss:
                if (GetWeaponSkill(attacker) is SkillDef skill)
                    attacker.Skills.ApplyXp(skill, 1);
                break;
            case AttackResultTypes.Dodge:
            case AttackResultTypes.Parry:
                break;
            case AttackResultTypes.Critical:
            case AttackResultTypes.Hit:
                var damage = result.Damage;
                ResourcesSystem.RequestApplyDelta(defender, ResourceDefOf.Health, -damage.Value, attacker);
                break;
            default:
                throw new UnreachableException();
        }

    }
}
