using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Stats;

namespace Project1.Core.Systems.Attributes
{
    sealed class Attribute_Strength : AttributeWorker
    {
        public override void Tick(Actor obj, AttributeRuntime attributeStat)
        {
            var enc = StatDefOf.Encumberance.CalculateFor(obj);
            this.Award(obj, attributeStat, enc);
        }
        internal override void Award(Actor obj, AttributeRuntime attributeStat, float p)
        {
            var stamina = obj.Resources.View(ResourceDefOf.Stamina);
            var strAwardMultiplier = 1 + (int)(stamina.Def.Worker.Thresholds.Count * (1 - stamina.CurrentThreshold.Value));
            attributeStat.AddToProgress(strAwardMultiplier * p);
        }
    }
}
