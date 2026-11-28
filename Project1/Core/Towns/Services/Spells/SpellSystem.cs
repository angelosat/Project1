using Project1.Core.Entities.Actors;
using Project1.Core.Resources;
using Project1.Core.Simulation;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Magic;
using Project1.Core.World.Combat;
using Project1.Framework;
using System;
using System.Diagnostics;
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

    private static void OnActorCastSpell(ActorCastSpellEvent e)
    {
        var world = e.World;
        if (!world.Net.IsServer)
            return;
        var actor = world.Resolve<Actor>(e.ActorId);
        var target = world.Resolve<Actor>(e.TargetId);
        var spell = e.SpellDef;

        if (!CanCastSpell(actor, spell))
            throw new InvalidOperationException(
                $"{actor} tried to cast unavailable spell {spell}"
                );

        switch (spell.Category)
        {
            case SpellCategory.Neutral:
            case SpellCategory.Defensive:
                ApplySpellEffects(target, spell);
                break;

            case SpellCategory.Offensive:
                CombatSystem.ResolveMagicHit(actor, target, spell);
                break;

            default:
                throw new UnreachableException();
        }
        ConsumeResource(actor, spell);
        TriggerCooldown(actor, spell);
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

    static void ConsumeResource(Actor caster, SpellDef spell)
    {
        if (spell.Cost is { } cost)
            caster.Resources.ApplyDelta(cost.Resource, -cost.Value);
    }

    static void TriggerCooldown(Actor caster, SpellDef spell)
    {
        var haste = 1f;
        if (spell.Cooldown is { } cooldown)
            caster.Spellbook.TriggerCooldown(spell, caster.World.CurrentTick + (int)(cooldown * haste));
    }

    static internal void ApplySpellEffects(Actor target, SpellDef spell)
    {
        var world = (StaticWorld)target.World;
        foreach (var (config, schedule) in spell.EffectsNew)
        {
            world.Events.Post(new ActorEffectAppliedNewNewEvent(world,
                                                                target.RefId,
                                                                config,
                                                                schedule,//EffectSchedule.Timed(spell.TickPeriod, spell.TickCount),
                                                                new() { School = spell.School }));
        }
    }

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
