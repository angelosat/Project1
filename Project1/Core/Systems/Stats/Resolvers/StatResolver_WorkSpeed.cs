using Project1.Core.Entities.Actors;
using Project1.Core.Gear;
using Project1.Core.Stats;
using Project1.Core.Systems.Resources;

namespace Project1.Core.Entities.Stats.Resolvers;

//sealed class StatResolver_WorkSpeed : StatResolver
//{
//    public override float CalculateActorStat(StatDef def, Actor actor)
//    {
//        //var actor = obj as Actor;
//        var toolspeed = actor.Gear.GetGear(GearSlotDefOf.Mainhand)?.GetStat(StatDefOf.ItemSpeed) ?? 0;
//        var speed = 1 + toolspeed;

//        var stamina = actor.Resources.View(ResourceDefOf.Stamina);
//        speed *= stamina.CurrentThreshold.Value;

//        return speed;
//    }
//}
