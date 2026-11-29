using Microsoft.Xna.Framework;

namespace Project1.Core.Systems.Resources;

//[EnsureStaticCtorCall]
public static class ResourceDefOf
{
    static public readonly ResourceDef Health = new("Health", typeof(Resource_Health)) { SupportsRestore = true, SupportsFortify = true };
    static public readonly ResourceDef Mana = new("Mana", typeof(ResourcePassive)/*, baseRegenRate: .01f*/) { SupportsRestore = true, SupportsFortify = true, Color = Color.RoyalBlue };
    static public readonly ResourceDef Stamina = new("Stamina", typeof(Resource_Stamina)) { SupportsRestore = true, SupportsFortify = true };
    static public readonly ResourceDef Durability = new("Durability", typeof(ResourcePassive));
    static public readonly ResourceDef HitPoints = new("Hit Points", typeof(Resource_HitPoints));
    static public readonly ResourceDef Fuel = new("Fuel", typeof(ResourcePassive));
    static public readonly ResourceDef RepairCharges = new("Repair Charges", typeof(ResourcePassive));
    static public readonly ResourceDef Assembly = new("Assembly", typeof(ResourcePassive));
    static public readonly ResourceDef Patience = new("Patience", typeof(Resource_Patience)/*, baseRegenRate: .001f*/) { SupportsRestore = true, SupportsFortify = true };
    static public readonly ResourceDef Cash = new("Cash", typeof(ResourcePassive)) { Color = Color.Yellow };

    static ResourceDefOf()
    {
        Def.Register(typeof(ResourceDefOf));
    }
}
