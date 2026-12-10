using Project1.Core.Entities;
using Project1.Core.Simulation;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Stats;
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
        //var power = StatDefOf.ItemPower.Worker.CalculateItemStat(item);
        //var speed = StatDefOf.ItemSpeed.Worker.CalculateItemStat(item);
        //comp.IntrinsicStats[StatDefOf.ItemPower] = power;
        //comp.IntrinsicStats[StatDefOf.ItemSpeed] = speed;
        //comp.IntrinsicStats[StatDefOf.Variance] = 3;

        comp.AddAttribute(GearAttributeDefOf.Damage);
        comp.AddAttribute(GearAttributeDefOf.Speed);
    }
    public override IEnumerable<LabelNew> GetControls(Entity item)
    {
        var comp = item.ToolComponent;
        var profile = item.Profile as GearProfileDef;
        //var stats = comp.IntrinsicStats;
        //if (profile.Damage is not null)
        //{
        //    var magnitude = stats[StatDefOf.ItemPower];
        //    var variance = CombatSystem.DamageVariance;
        //    var min = MathF.Round(magnitude * (1 - variance), MidpointRounding.AwayFromZero);
        //    var max = MathF.Round(magnitude * (1 + variance), MidpointRounding.AwayFromZero);
        //    yield return new LabelNew($"{min} - {max} {profile.Damage.LabelReadable}");

        //}
        if (profile.Damage is not null)
        {
            var magnitude = comp.GetAttribute(GearAttributeDefOf.Damage);
            var variance = CombatSystem.DamageVariance;
            var min = MathF.Round(magnitude * (1 - variance), MidpointRounding.AwayFromZero);
            var max = MathF.Round(magnitude * (1 + variance), MidpointRounding.AwayFromZero);
            yield return new LabelNew(() => $"{min} - {max} {profile.Damage.LabelReadable}");
        }
        var speed = comp.GetAttribute(GearAttributeDefOf.Speed);
        //yield return new LabelNew(() => $"Speed: {new SimulationDuration(Ticks.FromSeconds(speed)).FormatRealTime()}");
        yield return new LabelNew(() => $"Speed: {speed}");
        if (profile.ToolUses is not null)
            foreach (var usage in profile.ToolUses)
            {
                var final = ToolSystem.GetFinalValue(item, usage);
                yield return new LabelNew($"{final.ToString(StatDefOf.ItemPower.Format)} {usage.LabelReadable}");
            }
        yield break;
    }
}