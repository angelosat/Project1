using Project1.Core.AI;
using Project1.Core.AI.Personality;
using Project1.Core.Attributes;
using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Gear;
using Project1.Core.Interactions;
using Project1.Core.Skills;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Stats;
using Project1.Core.Systems.Stats.Resolvers;
using Project1.Core.Systems.Tools;
using System.Collections.Generic;

namespace Project1.Core.Stats;

public static class StatDefOf
{
    //public static readonly StatDef TotalHits = new("Total Hits", typeof(StatResolver), null);
    //public static readonly StatDef TotalPreventedDamage = new("Total Prevented Damage", typeof(StatResolver), null);

    public static readonly StatDef FleeChance = new("Flee Chance", typeof(StatResolver), null)
    {
        Type = StatDef.Types.Percentile,
        IsActorStat = true
    };

    public static readonly StatDef AvoidCombatEncounter = new("Avoid Combat", typeof(StatResolver), null)
    {
        Type = StatDef.Types.Percentile,
        IsActorStat = true
    };

public static readonly StatDef MaxHaulWeight = new("Max Haul Weight", typeof(StatResolver_WorkEffectiveness), typeof(InventoryComp))
    {
        Description = "Exceeding the limit will drain stamina",
        IsActorStat = true
    };

    public static readonly StatDef Encumberance = new("Encumberance", typeof(StatResolver_Encumberance), typeof(InventoryComp))
    {
        Description = "Being encumbered affects walking speed.",
        IsActorStat = true
    };

    public static readonly StatDef MoveSpeed = new("Move Speed", typeof(StatResolver_MoveSpeed), typeof(MobileComp))
    {
        Description = "Speed of walking",
        Type = StatDef.Types.Percentile,
        //BaseValue = 1f,
        BaseValue = 100f,
        IsActorStat = true
    };

    public static readonly StatDef SwingSpeed = new("Swing Speed", typeof(StatResolver))
    {
        Description = "Speed of equipped main hand swing",
        Type = StatDef.Types.Percentile,
        BaseValue = 1f,
        IsActorStat = true
    };

    public static readonly StatDef CriticalChance = new ("Critical Chance", typeof(StatResolver))
    {
        Description = "Critical chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .05f,
        BaseValue = 5f,
        IsActorStat = true
    };

    public static readonly StatDef MeleeHitChance = new("Melee Hit Chance", typeof(StatResolver_MeleeHitChance))
    {
        Description = "Hit chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .5f,
        //BaseValue = 50f,
        IsActorStat = true
    };

    public static readonly StatDef SpellHitChance = new("Spell Hit Chance", typeof(StatResolver_SpellHitChance))
    {
        Description = "Spell Hit Chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .5f,
        //BaseValue = 50f,
        IsActorStat = true
    };

    public static readonly StatDef SpellCritChance = new("Spell Crit Chance", typeof(StatResolver_SpellHitChance))
    {
        Description = "Spell Crit Chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .5f,
        //BaseValue = 50f,
        IsActorStat = true
    };

    public static readonly StatDef DodgeChance = new("Dodge Chance", typeof(StatResolver_DodgeChance))
    {
        Description = "Hit chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .05f,
        //BaseValue = 5f,
        IsActorStat = true
    };

    public static readonly StatDef ParryChance = new("Parry Chance", typeof(StatResolver_ParryChance))
    {
        Description = "Hit chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .05f//5f,
        Format = "0.##",
        IsActorStat = true
    };

    public static readonly StatDef StaminaThresholdForWork = new("Stamina Threshold For Work", typeof(StatResolver_StaminaWorkThreshold), typeof(ResourcesComp))
    {
        Description = "Won't start new tasks if stamina below this percentage.",
        IsActorStat = true
    };

    public static readonly StatDef MoodChangeRate = new("Mood Change Rate", typeof(StatResolver_MoodChangeRate), typeof(AIComp))
    {
        Description = "The speed at which mood changes to reach target value.",
        IsActorStat = true
    };

    public static readonly StatDef MaxPatience = new("MaxPatience Max", typeof(StatResolver_Patience), typeof(AIComp))
    {
        Description = "Capacity for patience.",
        IsActorStat = true
    };

    public static readonly StatDef Armor = new("Armor", typeof(StatResolver_Armor), typeof(GearComp))
    {
        Description = "Protection against damage.",
        Type = StatDef.Types.Scalar,
        BaseValue = 10f,
        IsActorStat = true
    };

    public static readonly StatDef Damage = new("Damage", typeof(StatResolver_Damage), typeof(ToolComp))
    {
        Description = "Amount of damage.",
        Type = StatDef.Types.Scalar,
        StringFormat = "0",
        Format = "#",
        IsActorStat = true
    };

    public static readonly StatDef Unarmed = new("Unarmed", typeof(StatResolver_Unarmed), typeof(ToolComp))
    {
        Description = "Amount of Unarmed damage.",
        Type = StatDef.Types.Scalar,
        StringFormat = "0",
        Format = "#",
        IsActorStat = true
    };

    public static readonly StatDef ItemPower = new("Power", typeof(StatResolver_ToolEffectiveness), typeof(ToolComp))
    {
        Description = "Amount of work produced with each hit of the tool.",
        Type = StatDef.Types.Scalar,
        StringFormat = "0",
        Format = "#"
    };

    //public static readonly StatDef Variance = new("Variance", typeof(StatResolver), null);
    
    //public static readonly StatDef ItemSpeed = new("Speed", typeof(StatResolver_ToolSwingSpeed), typeof(ToolComp))
    //{
    //    Description = "Determines time between each tool strike.",
    //    Type = StatDef.Types.Scalar,
    //    StringFormat = "0.##",
    //    Format = "0.#0"
    //};

    //public static readonly StatDef WorkSpeed = new("Work Speed", typeof(StatResolver_WorkSpeed), typeof(WorkComponent))
    //{
    //    Description = "Work speed",
    //    Type = StatDef.Types.Scalar,
    //    StringFormat = "+##0%",
    //    Format = "#.#0"
    //};
    public static readonly StatDef WorkEffectiveness = new("Work Effectiveness", typeof(StatResolver_WorkEffectiveness), typeof(ToolComp))
    {
        Description = "Work effectiveness",
        Type = StatDef.Types.Scalar,
        StringFormat = "+##0"
    };

    public static readonly StatDef WeaponLearning = new("Weapon Learning", typeof(StatResolver_WeaponLearning))
    {
        Type = StatDef.Types.Percentile,
        IsActorStat = true
    };

    public static readonly StatDef SpellPowerBonus = new("Spell Power Bonus", typeof(StatResolver_SpellPowerBonus))
    {
        Type = StatDef.Types.Percentile,
        IsActorStat = true
    };

    static StatDefOf()
    {
        Def.Register(typeof(StatDefOf));

        List<Def> toRegister = [];
        foreach (var target in Def.Get<ToolUseDef>())
            toRegister.Add(new StatDef($"{target.LabelReadable} Work", target, typeof(StatResolver_ActorWorkEffectiveness), typeof(ToolComp))
            {
                Type = StatDef.Types.Percentile,
                IsActorStat = true
            });
        foreach (var target in Def.Get<ToolUseUnarmedDef>())
            toRegister.Add(new StatDef($"Unarmed {target.LabelReadable}", target, typeof(StatResolver_ActorUnarmedWorkAmount), typeof(ToolComp)) 
            {   
                EligibleBonusTargets = [GearRoleDefOf.Feet, GearRoleDefOf.Torso, GearRoleDefOf.Head],  
                Type = StatDef.Types.Scalar ,
                BaseValue = 1f,
                IsActorStat = true
            });
        foreach (var target in Def.Get<AttributeDef>())
            toRegister.Add(new StatDef($"{target.LabelReadable}", target, typeof(StatResolver_ActorAttributeBonus), typeof(ToolComp))
            {
                Type = StatDef.Types.Scalar,
                IsActorStat = true
            });
        foreach (var target in Def.Get<TraitDef>())
            toRegister.Add(new StatDef($"{target.LabelReadable} trait", target, typeof(StatResolver_ActorTraitBonus), typeof(ToolComp))
            {
                Type = StatDef.Types.Scalar,
                IsActorStat = true
            });
        foreach (var target in Def.Get<ResourceDef>())
            toRegister.Add(new StatDef($"{target.LabelReadable}", target, typeof(StatResolver_ActorResourceBonus), typeof(ToolComp))
            {
                Type = StatDef.Types.Scalar,
                IsActorStat = true
            });
        foreach (var target in Def.Get<SkillDef>())
            toRegister.Add(new StatDef($"{target.LabelReadable} skill", target, typeof(StatResolver_ActorSkillBonus), typeof(ToolComp))
            {
                Type = StatDef.Types.Scalar,
                IsActorStat = true
            });
        foreach (var target in Def.Get<DamageResistanceDef>())
            toRegister.Add(new StatDef($"{target.LabelReadable} resistance", target, typeof(StatResolver_ActorResistanceBonus), typeof(ToolComp))
            { 
                EligibleBonusTargets = [GearRoleDefOf.Feet, GearRoleDefOf.Torso, GearRoleDefOf.Head],
                Type = StatDef.Types.Percentile,
                IsActorStat = true
            });

        //foreach()

        foreach (var to in toRegister)
            Def.Register(to);
    }
}
