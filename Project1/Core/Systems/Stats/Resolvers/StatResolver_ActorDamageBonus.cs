using Project1.Core.Entities.Actors;
using System.Linq;

namespace Project1.Core.Entities.Stats.Resolvers
{
    sealed class StatResolver_ActorDamageBonus : StatResolver<DamageDef>
    {
        readonly DamageDef Target;

        public StatResolver_ActorDamageBonus(DamageDef target)
        {
            Target = target;
        }

        public StatResolver_ActorDamageBonus()
        {

        }
       
        public override float CalculateActorStat(StatDef def, Actor actor)
        {
            return 0;
        }

        internal override string Format(StatDef def, Entity item)
        {
            return $"{Target.LabelReadable} damage";
        }

        protected override float CalculateActorStat(StatDef statDef, DamageDef targetDef, Actor actor)
            => 0;
    }
}