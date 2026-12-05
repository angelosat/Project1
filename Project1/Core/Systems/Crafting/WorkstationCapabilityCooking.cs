using Project1.Core.Animations;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using System.Collections.Generic;

namespace Project1.Core.Systems.Crafting;

public sealed class WorkstationCapabilityCooking : WorkstationCapabilityWorker
{
    public override WorkstationCapabilityDef CapabilityDef => WorkstationCapabilityDefOf.Cooking;
    public override bool CreatesUnfinished => false;
    public override SkillDef CraftingSkill => SkillDefOf.Cooking;
    public override (ResourceDef resource, int value) ResourceConsumption => (ResourceDefOf.Fuel, 5);

    public override IEnumerable<AddOrderRequest> GetAddOrderRequests(BlockWorkstationComp comp)
    {
        yield return new(this.CapabilityDef, ConsumableDefOf.Pie);
    }

    public override IEnumerable<CraftingRule> GetCraftingRulesStruct(Def recipe)
    {
        yield return new CraftingRule(BoneDefOf.Item, ItemDefOf.Ingredient, [MaterialRefinementDefOf.FruitRaw, MaterialRefinementDefOf.MeatRaw], [MaterialTypeDefOf.Fruit, MaterialTypeDefOf.Flesh], 1);
    }

    public override IEnumerable<BoneDef> GetBoneLayout()
    {
        yield return BoneDefOf.Item;
    }

    internal override int GetOutputStackSize(Def recipe)
        => ItemDefOf.Consumable.StackCapacity;
    
}
