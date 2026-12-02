using Project1.Core.Entities.Actors;
using Project1.Core.Gear;
using Project1.Core.Stats;
using Project1.Core.Systems.Resources;
using Project1.Framework.Helpers;
using System;

namespace Project1.Core.Interactions
{
    internal sealed class InteractionResolverDef(string name, Type workerType) : Def(name)
    {
        internal InteractionResolver Worker = ActivatorSafe<InteractionResolver>.CreateInstance(workerType);
    }
    internal abstract class InteractionResolver
    {
        internal abstract float Resolve(Actor actor);
    }
    internal sealed class WorkSpeedResolver : InteractionResolver
    {
        internal override float Resolve(Actor actor)
        {
            var tool = actor.GetEquipmentSlot(GearSlotDefOf.Mainhand);
            var toolspeed = /*tool?.Stats[StatDefOf.ItemSpeed] ??*/ 0f;

            var speed = 1 + toolspeed;

            var stamina = actor.Resources.View(ResourceDefOf.Stamina);
            speed *= stamina.CurrentThreshold.Value;

            return speed;
        }
    }
}
