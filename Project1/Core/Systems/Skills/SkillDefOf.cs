using Project1.Framework;
using Project1.Framework.UI;

namespace Project1.Core.Systems.Skills;

[EnsureStaticCtorCall]
public static class SkillDefOf
{
    static public readonly SkillDef DisarmTraps = new("DisarmTraps")
    {
        Description = "Chance to successfully disarm traps.",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Smithing = new("Smithing")
    {
        Description = "Efficiency when working with metals.",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Digging = new("Digging")
    {
        Description = "Efficiency when digging soil, gravel, mud, and sand.",
        Icon = new Icon(UIManager.Icons32, 12, 32),
        //AffectedStats = [StatDefOf.ToolSpeed, StatDefOf.ToolEffectiveness],
    };
    static public readonly SkillDef Mining = new("Mining")
    {
        Description = "Efficiency when mining stone and minerals.",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Construction = new("Construction")
    {
        Description = "Efficiency when building structures such as furniture or walls.",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Cooking = new("Cooking")
    {
        Description = "cooking description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Tinkering = new("Tinkering")
    {
        Description = "Tinkering description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Social = new("Social")
    {
        Description = "Social description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Argiculture = new("Argiculture")
    {
        Description = "Argiculture description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Carpentry = new("Carpentry")
    {
        Description = "Carpentry description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    //static public readonly SkillDef Alchemy = new("Alchemy")
    //{
    //    Description = "Alchemy description",
    //    Icon = new Icon(UIManager.Icons32, 12, 32)
    //};
    static public readonly SkillDef Crafting = new("Crafting")
    {
        Description = "Crafting description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Plantcutting = new("Plantcutting")
    {
        Description = "Plantcutting description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Scribing = new("Scribing")
    {
        Description = "Scribing description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Exploration = new("Exploration")
    {
        Description = "Exploration description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Scouting = new("Scouting")
    {
        Description = "Scouting description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Melee = new("Melee")
    {
        Description = "Melee description",
        Icon = new Icon(UIManager.Icons32, 12, 32)
    };
    static public readonly SkillDef Unarmed = new("Unarmed");
    static public readonly SkillDef Swords = new("Swords");
    static public readonly SkillDef Axes = new("Axes");
    static public readonly SkillDef Maces = new("Maces");
    static public readonly SkillDef Daggers = new("Daggers");

    static public readonly SkillDef Holy = new("Holy");
    static public readonly SkillDef Nature = new("Nature");
    static public readonly SkillDef Fire = new("Fire");


    static SkillDefOf()
    {
        Def.Register(typeof(SkillDefOf));
    }
}
