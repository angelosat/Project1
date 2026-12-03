using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

[EnsureStaticCtorCall]
public class ItemRoleDefOf
{
    public static readonly ItemRoleDef Gear = new("Gear", typeof(ItemRoleWorker_Gear));
    public static readonly ItemRoleDef Cash = new("Cash", typeof(ItemRoleWorker_Cash));
    public static readonly ItemRoleDef Fortify = new("Fortify", typeof(ItemRoleWorker_Fortify));
    public static readonly ItemRoleDef Restore = new("Restore", typeof(ItemRoleWorker_Restore));
    public static readonly ItemRoleDef Need = new("Need", typeof(ItemRoleWorker_Need));
    public static readonly ItemRoleDef Nutrition = new("Nutrition", typeof(ItemRoleWorker_Nutrition));
    public static readonly ItemRoleDef Tool = new("Tool", typeof(ItemRoleWorker_Tool));
    public static readonly ItemRoleDef TownPortal = new("TownPortal", typeof(ItemRoleWorker_TownScroll));

    static ItemRoleDefOf()
    {
        var contexts = Def.Get<ItemRoleContextDef>();

        var toRegister = new List<ItemRoleDef>();
        //foreach (var contextDef in contexts)
        //    toRegister.AddRange(contextDef.WorkerRole.GetValidTargetDefs().Select(d => new ItemRoleDef(contextDef, d)));
        foreach (var contextDef in contexts)
            toRegister.AddRange(contextDef.WorkerContext.GenerateRoles(contextDef));
        foreach (var role in toRegister)
            Def.Register(role);
    }
}
