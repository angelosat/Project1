using Project1.Core.Entities.Actors;
using Project1.Core.Gear;
using Project1.Core.Stats;
using Project1.Core.Systems.Resources;

namespace Project1.Core.Entities.Stats.Resolvers;

sealed class StatWorkSpeed : StatResolver
{
    public override float CalculateItemStat(Entity obj)
    {
        var actor = obj as Actor;
        var toolspeed = actor.Gear.GetGear(GearSlotDefOf.Mainhand)?.GetStat(StatDefOf.ItemSpeed) ?? 0;
        var speed = 1 + toolspeed;

        var stamina = obj.Resources.ViewOld(ResourceDefOf.Stamina);
        speed *= stamina.CurrentThreshold.Value;

        return speed;
    }
}
