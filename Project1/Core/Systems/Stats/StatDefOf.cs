using Project1.Core.AI;
using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Stats;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Stats.Resolvers;
using Project1.Core.Systems.Tools;

namespace Project1.Core.Systems.Stats;

public static class StatDefOf
{
    public static readonly StatDef FleeChance = new("Flee Chance", typeof(StatResolver_FleeChance), null)
    {
        Type = StatDef.Types.Percentile,
    };

    //public static readonly StatDef AvoidCombatEncounter = new("Avoid Combat", typeof(StatResolver), null)
    //{
    //    Type = StatDef.Types.Percentile,
    //};

//public static readonly StatDef MaxHaulWeight = new("Max Haul Weight", typeof(StatResolver_WorkEffectiveness), typeof(InventoryComp))
//    {
//        Description = "Exceeding the limit will drain stamina",
//    };

    public static readonly StatDef Encumberance = new("Encumberance", typeof(StatResolver_Encumberance), typeof(InventoryComp))
    {
        Description = "Being encumbered affects walking speed.",
    };

    public static readonly StatDef MoveSpeed = new("Move Speed", typeof(StatResolver_MoveSpeed), typeof(MobileComp))
    {
        Description = "Speed of walking",
        Type = StatDef.Types.Percentile,
        //BaseValue = 1f,
        BaseValue = 1f,
    };

    public static readonly StatDef SwingSpeed = new("Swing Speed", typeof(StatResolver_SwingSpeed))
    {
        Description = "Speed of equipped main hand swing",
        Type = StatDef.Types.Percentile,
        BaseValue = 1f,
    };

    public static readonly StatDef CriticalChance = new ("Critical Chance", typeof(StatResolver_MeleeCritChance))
    {
        Description = "Critical chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .05f,
        BaseValue = .05f,
    };

    public static readonly StatDef MeleeHitChance = new("Melee Hit Chance", typeof(StatResolver_MeleeHitChance))
    {
        Description = "Hit chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .5f,
        //BaseValue = 50f,
    };

    public static readonly StatDef SpellHitChance = new("Spell Hit Chance", typeof(StatResolver_SpellHitChance))
    {
        Description = "Spell Hit Chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .5f,
        //BaseValue = 50f,
    };

    public static readonly StatDef SpellCritChance = new("Spell Crit Chance", typeof(StatResolver_SpellHitChance))
    {
        Description = "Spell Crit Chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .5f,
        //BaseValue = 50f,
        //IsActorStat = true
    };

    public static readonly StatDef DodgeChance = new("Dodge Chance", typeof(StatResolver_DodgeChance))
    {
        Description = "Hit chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .05f,
        //BaseValue = 5f,
        //IsActorStat = true
    };

    public static readonly StatDef ParryChance = new("Parry Chance", typeof(StatResolver_ParryChance))
    {
        Description = "Hit chance",
        Type = StatDef.Types.Percentile,
        //BaseValue = .05f//5f,
        Format = "0.##",
        //IsActorStat = true
    };
    /// <summary>
    /// "Health percentage under which the actor will consider themselves in danger."
    /// </summary>
    public static readonly StatDef RiskThreshold = new("Risk Threshold", typeof(StatResolver_RiskThreshold))
    {
        Description = "Health percentage under which the actor will consider themselves in danger.",
        Type = StatDef.Types.Percentile,
    };

    public static readonly StatDef AvoidAmbush = new("Avoid Ambush", typeof(StatResolver_AvoidAmbush))
    {
        Description = "Chance the actor will avoid ambushes during world exploration.",
        Type = StatDef.Types.Percentile,
    };

    public static readonly StatDef DisarmTraps = new("DisarmTraps", typeof(StatResolver_DisarmTram))
    {
        Description = "Chance the actor will disarm trapped treasure caches.",
        Type = StatDef.Types.Percentile,
    };

    public static readonly StatDef StaminaThresholdForWork = new("Stamina Threshold For Work", typeof(StatResolver_StaminaWorkThreshold), typeof(ResourcesComp))
    {
        Description = "Won't start new tasks if stamina below this percentage.",
        //IsActorStat = true
    };

    public static readonly StatDef MoodChangeRate = new("Mood Change Rate", typeof(StatResolver_MoodChangeRate), typeof(AIComp))
    {
        Description = "The speed at which mood changes to reach target value.",
    };

    public static readonly StatDef MaxPatience = new("MaxPatience Max", typeof(StatResolver_Patience), typeof(AIComp))
    {
        Description = "Capacity for patience.",
    };

    public static readonly StatDef Armor = new("Armor", typeof(StatResolver_Armor), typeof(GearComp))
    {
        Description = "Protection against damage.",
        Type = StatDef.Types.Scalar,
        BaseValue = 10f,
    };

    public static readonly StatDef Damage = new("Damage", typeof(StatResolver_Damage), typeof(ToolComp))
    {
        Description = "Amount of damage.",
        Type = StatDef.Types.Scalar,
        StringFormat = "0",
        Format = "#",
    };

    public static readonly StatDef Unarmed = new("Unarmed", typeof(StatResolver_Unarmed), typeof(ToolComp))
    {
        Description = "Amount of Unarmed damage.",
        Type = StatDef.Types.Scalar,
        StringFormat = "0",
        Format = "#",
    };

    public static readonly StatDef ItemPower = new("Power", typeof(StatResolver_ToolEffectiveness), typeof(ToolComp))
    {
        Description = "Amount of work produced with each hit of the tool.",
        Type = StatDef.Types.Scalar,
        StringFormat = "0",
        Format = "#"
    };

    //public static readonly StatDef WorkEffectivenessOld = new("Work Effectiveness", typeof(StatResolver_WorkEffectiveness), typeof(ToolComp))
    //{
    //    Description = "Work effectiveness",
    //    Type = StatDef.Types.Scalar,
    //    StringFormat = "+##0"
    //};

    public static readonly StatDef WeaponLearning = new("Weapon Learning", typeof(StatResolver_WeaponLearning))
    {
        Type = StatDef.Types.Percentile,
    };

    public static readonly StatDef SpellPowerBonus = new("Spell Power Bonus", typeof(StatResolver_SpellPowerBonus))
    {
        Type = StatDef.Types.Percentile,
    };

    /// <summary>
    /// Expects a <see cref="SkillDef"/> target def.
    /// </summary>
    public static readonly StatDef SkillBonus = new("Skill Bonus", typeof(StatResolver_ActorSkillBonus))
    {
        Type = StatDef.Types.Scalar
    };

    /// <summary>
    /// Expects a <see cref="SkillDef"/> target def.
    /// </summary>
    public static readonly StatDef HarvestSpeed = new("Harvest Speed", typeof(StatResolver_HarvestSpeed))
    {
        Type = StatDef.Types.Percentile
    };

    /// <summary>
    /// Expects a <see cref="DamageDef"/> target def.
    /// </summary>
    public static readonly StatDef ResistanceBonus = new("Resistance Bonus", typeof(StatResolver_ActorResistanceBonus))
    {
        Type = StatDef.Types.Percentile
    };

    /// <summary>
    /// Expects a <see cref="ToolUseDef"/> target def.
    /// </summary>
    public static readonly StatDef ToollessWork = new("Toolless", typeof(StatResolver_ActorUnarmedWorkAmount))
    {
        Type = StatDef.Types.Scalar,
        BaseValue = 1f
    };

    /// <summary>
    /// Expects a <see cref="ToolUseDef"/> target def.
    /// </summary>
    public static readonly StatDef WorkEffectiveness = new("Work Effectiveness", typeof(StatResolver_ActorWorkEffectiveness))
    {
        Type = StatDef.Types.Percentile
    };

    static StatDefOf()
    {
        Def.Register(typeof(StatDefOf));

        //List<Def> toRegister = [];
        //foreach (var target in Def.Get<ToolUseDef>())
        //    toRegister.Add(new StatDef($"{target.LabelReadable} Work", target, typeof(StatResolver_ActorWorkEffectiveness), typeof(ToolComp))
        //    {
        //        Type = StatDef.Types.Percentile,
        //    });
        //foreach (var target in Def.Get<ToolUseUnarmedDef>())
        //    toRegister.Add(new StatDef($"Unarmed {target.LabelReadable}", target, typeof(StatResolver_ActorUnarmedWorkAmount), typeof(ToolComp)) 
        //    {   
        //        EligibleBonusTargets = [GearRoleDefOf.Feet, GearRoleDefOf.Torso, GearRoleDefOf.Head],  
        //        Type = StatDef.Types.Scalar ,
        //        BaseValue = 1f,
        //    });
        //foreach (var target in Def.Get<AttributeDef>())
        //    toRegister.Add(new StatDef($"{target.LabelReadable}", target, typeof(StatResolver_ActorAttributeBonus), typeof(ToolComp))
        //    {
        //        Type = StatDef.Types.Scalar,
        //    });
        //foreach (var target in Def.Get<TraitDef>())
        //    toRegister.Add(new StatDef($"{target.LabelReadable} trait", target, typeof(StatResolver_ActorTraitBonus), typeof(ToolComp))
        //    {
        //        Type = StatDef.Types.Scalar,
        //    });
        //foreach (var target in Def.Get<ResourceDef>())
        //    toRegister.Add(new StatDef($"{target.LabelReadable}", target, typeof(StatResolver_ActorResourceBonus), typeof(ToolComp))
        //    {
        //        Type = StatDef.Types.Scalar,
        //    });
        //foreach (var target in Def.Get<SkillDef>())
        //    toRegister.Add(new StatDef($"{target.LabelReadable} skill", target, typeof(StatResolver_ActorSkillBonus), typeof(ToolComp))
        //    {
        //        Type = StatDef.Types.Scalar,
        //    });
        //foreach (var target in Def.Get<DamageResistanceDef>())
        //    toRegister.Add(new StatDef($"{target.LabelReadable} resistance", target, typeof(StatResolver_ActorResistanceBonus), typeof(ToolComp))
        //    { 
        //        EligibleBonusTargets = [GearRoleDefOf.Feet, GearRoleDefOf.Torso, GearRoleDefOf.Head],
        //        Type = StatDef.Types.Percentile,
        //    });
        //foreach (var to in toRegister)
        //    Def.Register(to);
    }
}
