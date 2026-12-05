using Project1.Core.Legacy.Crafting;
using Project1.Core.Legacy.Storage;
using System;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;

namespace Project1.Core
{
    partial class Reaction
    {
        [Obsolete]
        static public readonly Reaction Repairing = new Reaction("Repair", SkillDefOf.Tinkering)
            .AddBuildSite(IsWorkstation.Types.Workbench)
            .AddIngredient(new Ingredient("item")
                .SetAllowed(ItemCategoryDefOf.Equipment, true)
                .AddResourceFilter(ResourceDefOf.Durability)
                .Preserve())
            .AddProduct(new Product("item").RestoreDurability());
    }
}
