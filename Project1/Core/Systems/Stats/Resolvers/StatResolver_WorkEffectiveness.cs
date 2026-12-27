//using Project1.Core.Animations;
//using Project1.Core.Entities.Actors;
//using Project1.Core.Systems.Gear;
//using Project1.Core.Systems.Stats;
//using System;

//namespace Project1.Core.Entities.Stats.Resolvers;

//[Obsolete]
//sealed class StatResolver_WorkEffectiveness : StatResolver
//{
//    public override float CalculateActorStat(StatDef def, Actor actor)
//    {
//        var val = actor[GearSlotDefOf.Mainhand]?.GetStat(StatDefOf.ItemPower) ?? actor.GetMaterial(BoneDefOf.RightHand).Density;
//        return val;
//    }
//}
