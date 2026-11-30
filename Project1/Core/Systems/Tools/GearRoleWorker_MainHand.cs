using Project1.Core.Entities;
using Project1.Core.Stats;
using Project1.Framework.UI;
using System.Collections.Generic;

namespace Project1.Core.Systems.Tools;

sealed class GearRoleWorker_MainHand : GearRoleWorker
{
    public override void InitIntrinsicStats(Entity item)
    {
        var comp = item.ToolComponent;
        var power = StatDefOf.ItemPower.Worker.CalculateItemStat(item);
        var speed = StatDefOf.ItemSpeed.Worker.CalculateItemStat(item);
        comp.ActorStatBonuses[StatDefOf.ItemPower] = power;
        comp.ActorStatBonuses[StatDefOf.ItemSpeed] = speed;
        comp.ActorStatBonuses[StatDefOf.Variance] = 3;
    }
    public override IEnumerable<LabelNew> GetControls(Entity item)
    {
        var comp = item.ToolComponent;
        var profile = item.Profile as GearProfileDef;
        var stats = comp.ActorStatBonuses;

        if (profile.Damage is not null)
        {
            var magnitude = stats[StatDefOf.ItemPower];
            var variance = stats[StatDefOf.Variance];
            (float min, float max) = (magnitude - variance, magnitude + variance);
            yield return new LabelNew($"{min} - {max} {profile.Damage.LabelReadable}");
        }

        if (profile.ToolUses is not null)
            foreach (var usage in profile.ToolUses)
            {
                var final = ToolSystem.GetFinalValue(item, usage);
                yield return new LabelNew($"{final.ToString(StatDefOf.ItemPower.Format)} {usage.LabelReadable}");
            }
        yield break;
    }
}