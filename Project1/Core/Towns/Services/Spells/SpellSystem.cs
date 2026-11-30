using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Stats;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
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

    static void ConsumeResource(Actor caster, SpellDef spell)
    {
        if (spell.Cost is { } cost)
            //caster.Resources.ApplyDelta(cost.Resource, -cost.Value);
            ResourcesSystem.RequestApplyDelta(caster, cost.Resource, -cost.Value, caster);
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

        if(spell.Category != SpellCategory.Offensive || IsHit(caster, spell))
            //ApplySpellEffects(caster, target, spell, CalculateScaleBonus(caster, spell));
            ApplySpellEffects(caster, target, spell, caster.Stats.GetResolved(StatDefOf.SpellPower));
        //switch (spell.Category)
        //{
        //    case SpellCategory.Neutral:
        //    case SpellCategory.Defensive:
        //        //ApplySpellEffects(target, spell);
        //        break;

        //    case SpellCategory.Offensive:
        //        var hit = IsHit(actor, spell);
        //        //scale = CombatSystem.ResolveMagicHit(actor, target, spell);
        //        break;

        //    default:
        //        throw new UnreachableException();
        //}
        //ApplySpellEffects(target, spell, scale);
        ConsumeResource(caster, spell);
        TriggerCooldown(caster, spell);
    }

    static bool IsHit(Actor caster, SpellDef spell)
    {
        var random = caster.World.Random;
        var toHit = (int)caster.Stats.GetResolved(StatDefOf.SpellHitChance);
        toHit = 100;
        var roll = random.Roll100(toHit);
        return roll;
    }

    private static float CalculateScaleBonus(Actor actor, SpellDef spell)
        => actor.Skills.GetLevel(spell.School.Skill) / 100f;
    

    static void TriggerCooldown(Actor caster, SpellDef spell)
    {
        var haste = 1f;
        if (spell.Cooldown is { } cooldown)
            caster.Spellbook.TriggerCooldown(spell, caster.World.CurrentTick + (int)(cooldown * haste));
    }

    //static internal void ApplySpellEffects(Actor caster, Actor target, SpellDef spell)
    //    => ApplySpellEffects(target, spell, CalculateScaling(caster, spell));

    static internal void ApplySpellEffects(Actor caster, Actor target, SpellDef spell, float scale)
    {
        var world = (StaticWorld)target.World;
        foreach (var spConfig in spell.EffectsNew)
        {
            world.Events.Post(new ActorEffectAppliedNewNewEvent(world,
                                                                target.RefId,
                                                                spConfig.Config,
                                                                spConfig.Schedule,
                                                                new EffectMetaData
                                                                {
                                                                    School = spell.School,
                                                                    ScaleBonus = scale,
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
        //=> _scorersByEffect[effect].Score(actor, target);
        => throw new Exception();

    static public float Score(Actor caster, Actor target, SpellDef spell)
        => spell.EffectsNew.Sum(e => e.Config.Score(target));

    //public static void SpellSuccess(Actor caster, Actor target, SpellDef spell)
    //{
    //    ConsumeResource(caster, spell);
    //    TriggerCooldown(caster, spell);
    //    ApplySpellEffects(target, spell);
    //}

    extension(Actor caster)
    {
        public void Cast(SpellDef spell, InteractionTarget target)
        {
            switch (spell.TargetType)
            {
                case TargetType.Null:
                    break;
                case TargetType.Entity:
                    caster.Cast(spell, target.Entity as Actor);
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

        public void Cast(SpellDef spell, Actor target)
        {
            //spell.Instant.CreateData().Perform(target);
            //var placeholderMagnitude = 50;
            //var effects = spell.Periodic;
            //foreach (var config in effects)
            //{
            //    var data = config.CreateData();
            //    var runtime = new EntityEffectRuntime()
            //    {
            //        Dto = data,
            //        TickInterval = spell.TickPeriod,
            //        TicksRemaining = spell.TickCount
            //    };
            //    target.Effects.Apply(runtime);
            //}
            //caster.Resources.ApplyDelta(ResourceDefOf.Mana, -spell.ManaCost);
            foreach (var (config, schedule) in spell.EffectsNew)
            {
                target.World.Events.Post(new ActorEffectAppliedNewNewEvent((StaticWorld)target.World,
                                                                           target.RefId,
                                                                           config,
                                                                           schedule));
            }
            //caster.Resources.ApplyDelta(ResourceDefOf.Mana, -spell.Cost);
            SpellSystem.ConsumeResource(caster, spell);
            //if (spell.Cost is { } cost)
            //    caster.Resources.ApplyDelta(cost.Resource, -cost.Value);
        }
    }
}
