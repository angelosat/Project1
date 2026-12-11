using Project1.Core.Entities.Actors;

namespace Project1.Core.Entities.Stats.Resolvers
{
    sealed class StatResolver_ActorResistanceBonus : StatResolver<DamageDef>
    {
        //internal override string Format(StatKey key, Entity item)
        //{
        //    return $"{key.TargetDef.LabelReadable} resistance";
        //}
        protected override float CalculateActorStat(StatDef statDef, DamageDef targetDef, Actor actor)
            => 0;
    }
}
