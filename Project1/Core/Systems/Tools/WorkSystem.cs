using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Stats;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Tools;

[EnsureStaticCtorCall]
public static class WorkSystem
{
    static readonly Dictionary<StatDef, ToolUseDef> StatToTooluse = [];

    static WorkSystem()
    {
        foreach (var def in StatSystem.AllStats.Where(s => s.Worker is StatResolver_ActorWorkEffectiveness))
            StatToTooluse[def] = def.TargetDef as ToolUseDef;
    }

    static public float GetFinalWorkAmount(Actor actor, ToolUseDef capability)
    {
        if (capability is null)
            return 1f;
        var mainHand = actor[GearSlotDefOf.Mainhand];
        if (mainHand is null)
        {
            var unarmedStatValue = actor[StatDefOf.ToollessWork, capability];
            return 10;
            return unarmedStatValue;
        }
        var profile = mainHand.Profile as GearProfileDef;
        var power = mainHand.ToolComponent.GetAttribute(GearAttributeDefOf.Damage);
        var itemMod = profile.ToolUsesModifiers.GetValueOrDefault(capability);
        var actorMod = actor[StatDefOf.WorkEffectiveness, capability];
        var final = power * itemMod * actorMod;
        final = Math.Max(final, 1);
        return final;
    }

    static public Dictionary<ToolUseDef, float> GetFinalWorkAmounts(Actor actor)
    {
        Dictionary<ToolUseDef, float> dic = [];
        var mainHand = actor[GearSlotDefOf.Mainhand];
        if (mainHand is null)
        {
            var workTypes = Def.Get<ToolUseDef>();
            foreach (var work in workTypes)
            {
                var unarmedStat = actor[StatDefOf.ToollessWork, work];
                dic.Add(work, unarmedStat);
            }
        }
        else
        {
            var profile = mainHand.Profile as GearProfileDef;
            //var power = mainHand.ToolComponent.IntrinsicStats[StatDefOf.ItemPower];
            var power = mainHand.ToolComponent.GetAttribute(GearAttributeDefOf.Damage);

            foreach (var (capability, mod) in profile.ToolUsesModifiers)
            {
                var final = power * mod;
                dic.Add(capability, final);
            }
        }
        return dic;
    }

    static public bool TryGetStatToToolUse(StatDef def, out ToolUseDef capability) =>
        StatToTooluse.TryGetValue(def, out capability);
}
