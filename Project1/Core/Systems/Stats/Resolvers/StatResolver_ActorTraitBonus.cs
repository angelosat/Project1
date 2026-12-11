using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Personality;
using System.Linq;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_ActorTraitBonus : StatResolver<TraitDef>
{
    public StatResolver_ActorTraitBonus(TraitDef target)
    {
        Target = target;
    }

    public StatResolver_ActorTraitBonus()
    {

    }
    readonly TraitDef Target;
    
    public override float CalculateActorStat(StatDef def, Actor actor)
    {
        var bonus = actor.Effects.GetStatMod(def) + actor.Gear.GetModifier(def);
        return bonus;
    }
    internal override bool IsApplicable(StatDef statDef, ActorDnaDef actorDef)
    {
        var target = (TraitDef)statDef.TargetDef;
        return actorDef.Traits.Contains(target);
    }
    internal override string Format(StatDef def, Entity item)
    {
        return $"{Target.LabelReadable} effectiveness";
    }

    protected override float CalculateActorStat(StatDef statDef, TraitDef targetDef, Actor actor)
    {
        var key = new StatKey(statDef, targetDef);
        var bonus = actor.Effects.GetStatMod(key) + actor.Gear.GetModifier(key);
        return bonus;
    }
}
