using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Resources;
using System.Linq;

namespace Project1.Core.Entities.Stats.Resolvers
{
    sealed class StatResolver_ActorResourceBonus : StatResolver<ResourceDef>
    {
        public StatResolver_ActorResourceBonus(ResourceDef target)
        {
            Target = target;
        }

        public StatResolver_ActorResourceBonus()
        {

        }
        readonly ResourceDef Target;
    
        public override float CalculateActorStat(StatDef def, Actor actor)
        {
            return 100;
        }
        internal override bool IsApplicable(StatDef statDef, ActorDnaDef actorDef)
        {
            var target = (ResourceDef)statDef.TargetDef;
            return actorDef.Resources.Contains(target);
        }
        internal override string Format(StatDef def, Entity item)
        {
            return $"{Target.LabelReadable} effectiveness";
        }

        protected override float CalculateActorStat(StatDef statDef, ResourceDef targetDef, Actor actor)
            => 0;
    }
}
