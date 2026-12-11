using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Personality;
using System.Linq;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatResolver_ActorTraitBonus : StatResolver<TraitDef>
{
    internal override bool IsApplicable(StatDef statDef, ActorDnaDef actorDef)
    {
        var target = (TraitDef)statDef.TargetDef;
        return actorDef.Traits.Contains(target);
    }
    
    protected override float CalculateActorStat(StatDef statDef, TraitDef targetDef, Actor actor)
    {
        var key = new StatKey(statDef, targetDef);
        var bonus = actor.Effects.GetStatMod(key) + actor.Gear.GetModifier(key);
        return bonus;
    }
}
