using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Stats;
using Project1.Core.Towns.Services.Spells;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;
using System.Linq;

#nullable enable

namespace Project1.Core.Systems.Magic;

[EnsureStaticCtorCall]
internal static class MagicSystem
{
    static MagicSystem()
    {
        Registry.WorldEventHooksClient.Register<ActorLearnSpellEvent>(OnActorLearnSpell);
        Registry.WorldEventHooksServer.Register<ActorLearnSpellEvent>(OnActorLearnSpell);
    }

    private static void OnActorLearnSpell(ActorLearnSpellEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var spell = e.SpellDef;
        actor.Spellbook.Add(spell);
    }

    public static void TeachSpell(Actor actor, SpellDef spell)
    {
        actor.World.Events.Post(new ActorLearnSpellEvent((StaticWorld)actor.World, actor.RefId, spell));
    }

    public static SpellDef? ConsiderDefensiveSpell(Actor actor, EffectDef effect, Def? effectTarget)
        => actor.Spellbook.Spells
        .Where(s => s.Category == SpellCategory.Defensive && 
                    SpellSystem.CanCastSpell(actor, s))
        .FirstOrDefault(s => s.Effects.Keys.Any(e => e.Def == effect && e.Target == effectTarget));

    public static bool TryConsiderSpellByEffect(Actor actor, EffectDef effect, Def? effectTarget, out SpellDef? spell)
    {
        spell = actor.Spellbook.Spells
            .Where(s => SpellSystem.CanCastSpell(actor, s))
            .FirstOrDefault(s => s.Effects.Keys.Any(e => e.Def == effect && e.Target == effectTarget));
        return spell is not null;
    }

    public static bool TryConsiderSpell(Actor actor, Func<SpellDef, bool> filter, out SpellDef? spell)
    {
        spell = actor.Spellbook.Spells
            .Where(s => SpellSystem.CanCastSpell(actor, s))
            .FirstOrDefault(filter);
        return spell is not null;
    }

    public static SpellDef? ConsiderOffensiveSpell(Actor actor, Actor target)
       => actor.Spellbook.Spells
       .Where(s => SpellSystem.CanCastSpell(actor, s))
       .Where(s => s.EffectsNew.All(e => !target.Effects.Any(e.Config)))
       .FirstOrDefault(s => s.Category == SpellCategory.Offensive);

    internal static void ApplyResourceDelta(Actor? source, Actor target, ResourceDef resource, DamageDef dmgType, int delta, SpellDef? spell, EffectApplicationType effectApplicationType)
    {
        float final = delta;
        //if(final < 0 && spell is not null)
        //{
        //    var type = spell.School.DamageType;
        //    var resistance = 1f - Math.Min(.95f, GetResistance(target, type));
        //    final *= resistance;
        //}
        if (final < 0 && dmgType is not null)
        {
            var resistance = 1f - Math.Min(.95f, GetResistance(target, dmgType));
            final *= resistance;
        }
        final = MathF.Round(final, MidpointRounding.AwayFromZero);

        //ArgumentOutOfRangeException.ThrowIfZero(final);
        //target.Resources.ApplyDelta(resource, final);
        ResourcesSystem.RequestApplyDelta(target, resource, final, source);
        target.World.Events.Post(new EffectResourceDeltaAppliedEvent((StaticWorld)target.World,
                                                                     source?.RefId ?? EntityRefId.Null,
                                                                     target.RefId,
                                                                     final,
                                                                     spell,
                                                                     effectApplicationType));
    }

    internal static float GetResistance(Actor actor, DamageDef damageType)
        //=> actor.Stats.GetFinal(StatSystem.GetDerivedStat(damageType));
        => actor.Stats.GetResolved(StatSystem.GetDerivedStat(DamageDefOf.GetResistanceDef(damageType)));
}

public enum EffectApplicationType { Direct, Periodic }

public record struct EffectResourceDeltaAppliedEvent(StaticWorld World,
                                                     EntityRefId Source,
                                                     EntityRefId Target,
                                                     float Delta,
                                                     SpellDef? Spell,
                                                     EffectApplicationType ApplicationType) 
    : IWorldEvent;

[NetworkReplicate]
public record struct ActorLearnSpellEvent(StaticWorld World, EntityRefId ActorId, SpellDef SpellDef)
    : IWorldEvent, ISerializableNewNew<ActorLearnSpellEvent>
{
    public static ActorLearnSpellEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            SpellDef = r.ReadDef<SpellDef>()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w
        .Write(this.ActorId)
        .Write(this.SpellDef);
}

[NetworkReplicate]
public record struct ActorCastSpellEvent(StaticWorld World, EntityRefId ActorId, EntityRefId TargetId, SpellDef SpellDef)
    : IWorldEvent, ISerializableNewNew<ActorCastSpellEvent>
{
    public static ActorCastSpellEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            TargetId = r.ReadEntityRefId(),
            SpellDef = r.ReadDef<SpellDef>()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w
        .Write(this.ActorId)
        .Write(this.TargetId)
        .Write(this.SpellDef);
}

//[NetworkReplicate]
//public record struct ActorFinishSpellEvent(StaticWorld World, EntityRefId ActorId, SpellDef SpellDef)
//    : IWorldEvent, ISerializableNewNew<ActorFinishSpellEvent>
//{
//    public static ActorFinishSpellEvent Create(IDataReader r)
//        => new()
//        {
//            ActorId = r.ReadEntityRefId(),
//            SpellDef = r.ReadDef<SpellDef>()
//        };

//    public readonly IDataWriter Write(IDataWriter w)
//        => w
//        .Write(this.ActorId)
//        .Write(this.SpellDef);
//}