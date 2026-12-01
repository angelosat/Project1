using Project1.Core.Entities;
using Project1.Core.Stats;
using Project1.Core.World.Combat;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Tools;

sealed class GearRoleWorker_MainHand : GearRoleWorker
{
    public override void InitIntrinsicStats(Entity item)
    {
        var comp = item.ToolComponent;
        var power = StatDefOf.ItemPower.Worker.CalculateItemStat(item);
        var speed = StatDefOf.ItemSpeed.Worker.CalculateItemStat(item);
        comp.IntrinsicStats[StatDefOf.ItemPower] = power;
        comp.IntrinsicStats[StatDefOf.ItemSpeed] = speed;
        //comp.IntrinsicStats[StatDefOf.Variance] = 3;
    }
    public override IEnumerable<LabelNew> GetControls(Entity item)
    {
        var comp = item.ToolComponent;
        var profile = item.Profile as GearProfileDef;
        var stats = comp.IntrinsicStats;

        if (profile.Damage is not null)
        {
            var magnitude = stats[StatDefOf.ItemPower];
            //var variance = stats[StatDefOf.Variance];
            var variance = CombatSystem.DamageVariance;
            //(float min, float max) = (magnitude * (1 - variance), magnitude * (1 + variance));
            //yield return new LabelNew($"{MathF.Round(min, MidpointRounding.AwayFromZero)} - {MathF.Round(max, MidpointRounding.AwayFromZero)} {profile.Damage.LabelReadable}");
            var min = MathF.Round(magnitude * (1 - variance), MidpointRounding.AwayFromZero);
            var max = MathF.Round(magnitude * (1 + variance), MidpointRounding.AwayFromZero);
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