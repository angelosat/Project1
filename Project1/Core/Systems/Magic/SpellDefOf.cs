using Project1.Core.AI;
using Project1.Core.AI.Behaviors;
using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Stats;
using Project1.Framework;

namespace Project1.Core.Systems.Magic;

public record struct SpellEffectConfig(EffectConfig Config,
                                       EffectSchedule Schedule)
{
    public override readonly string ToString()
       => $"{this.Config} {this.Schedule}";

    public readonly string ToString(Actor actor)
        => $"{this.Config.ToString(actor)} {this.Schedule}";
}

[EnsureStaticCtorCall]
public static class SpellDefOf
{
    public static readonly SpellDef Fireball = new("Fireball",
        TargetType.Entity,
        subject: SpellSubject.Other,
        category: SpellCategory.Offensive,
        school: SpellSchoolDefOf.Fire,
        cost: new(ResourceDefOf.Mana, 20),
        castTimeInSecs: 5,
        cooldown: Ticks.FromSeconds(30)
        )
    {
        EffectsNew = [
            new(new EffectConfig_ResourceDelta { Resource = ResourceDefOf.Health, DamageType = DamageDefOf.Fire, Delta = -10, RandomVariance = 3 }, EffectSchedule.Instant),
            new(new EffectConfig_ResourceDelta { Resource = ResourceDefOf.Health, DamageType = DamageDefOf.Fire, Delta = -3 }, EffectSchedule.Timed(Ticks.FromSeconds(2f), tickCount: 3))]
    };

    public static readonly SpellDef Healing = new("Healing",
        TargetType.Entity,
        subject: SpellSubject.Any,
        category: SpellCategory.Defensive,
        school: SpellSchoolDefOf.Holy,
        cost: new(ResourceDefOf.Mana, 20),
        castTimeInSecs: 5,
        cooldown: Ticks.FromSeconds(30))
    {
        EffectsNew = [new(new EffectConfig_ResourceDelta { Resource = ResourceDefOf.Health, DamageType = DamageDefOf.Holy, Delta = 50 }, EffectSchedule.Instant)]
    };

    public static readonly SpellDef Mending = new("Mending",
        TargetType.Entity,
        subject: SpellSubject.Any,
        category: SpellCategory.Defensive,
        school: SpellSchoolDefOf.Nature,
        cost: new(ResourceDefOf.Mana, 20),
        castTimeInSecs: 2)
    {
        EffectsNew = [new(new EffectConfig_ResourceDelta { Resource = ResourceDefOf.Health, DamageType = DamageDefOf.Nature, Delta = 50 }, EffectSchedule.Timed(Ticks.FromMinutes(5), 5))]
    };

    public static readonly SpellDef HealingPotion = new("HealingPotion",
            TargetType.Entity,
            subject: SpellSubject.Any,
            category: SpellCategory.Defensive,
            school: SpellSchoolDefOf.Holy,
            castTimeInSecs: 5)
    {
        EffectsNew = [
            new(new EffectConfig_ResourceDelta { Resource = ResourceDefOf.Health, DamageType = DamageDefOf.Nature, Delta = 10 }, EffectSchedule.Instant),
            new(new EffectConfig_ConsumableCooldown { Family = ConsumableDefOf.Potion }, EffectSchedule.Timed(Ticks.FromMinutes(30), 1))
        ]
    };

    public static readonly SpellDef MaxHealthBuff = new("MaxHealthBuff",
        TargetType.Entity,
        subject: SpellSubject.Any,
        category: SpellCategory.Defensive,
        SpellSchoolDefOf.Holy,
        cost: new(ResourceDefOf.Mana, 20),
        castTimeInSecs: 1)
    {
        EffectsNew = [new(new EffectConfig_ResourceFortify { Resource = ResourceDefOf.Health, Delta = 50 }, EffectSchedule.Timed(Ticks.FromHours(1), 1))]
    };

    public static readonly SpellDef Teleporting = new("Teleporting",
        TargetType.Entity,
        subject: SpellSubject.Self,
        category: SpellCategory.Neutral,
        SpellSchoolDefOf.Common,
        castTimeInSecs: 5)
    {
        EffectsNew = [new(new EffectConfig_TownTeleport(), EffectSchedule.Instant)]
    };

    static public readonly PlanDef PlanCastSpell = new("CastSpell", typeof(BehaviorExecutePlanNew), InteractionDefOf.CastSpell);

    static SpellDefOf() => Def.Register(typeof(SpellDefOf));
}