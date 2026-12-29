using Project1.Core.Animations;
using Project1.Core.Systems.Crafting;
using Project1.Core.Systems.Plants;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;
using Project1.Core.Towns;
using Project1.Core.Towns.AI;
using Project1.Core.Towns.Services.Shops;
using Project1.Core.Towns.Services.Spells;
using Project1.Framework;

namespace Project1.Core.Interactions;

[EnsureStaticCtorCall]
internal static class InteractionDefOf
{
    public static readonly InteractionDef BrowseProduct = new("BrowseProduct", typeof(Interaction_BrowseProduct))
    {
        BaseIncrement = 1,
    };
    public static readonly InteractionDef CastSpell = new("CastSpell", typeof(Interaction_Spell_Cast))
    {
        BaseIncrement = 1,
        ProgressBarColor = ResourceDefOf.Mana.Color,
    };
    public static readonly InteractionDef Chop = new("Chopping", typeof(Interaction_Chop))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Plantcutting,
        ToolUse = ToolUseDefOf.Chopping
    };
    public static readonly InteractionDef ClaimBoughtItem = new("ClaimBoughtItem", typeof(Interaction_ClaimBoughtItem))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef Construct = new("Building", typeof(Interaction_Build))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Construction,
        ToolUse = ToolUseDefOf.Building
    };
    public static readonly InteractionDef Craft = new("Crafting", typeof(Interaction_Crafting))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Crafting,
        ToolUse = ToolUseDefOf.Carpentry,
        Range = InteractionRange.InteractionSpot,
        SkillIncrease = SkillIncreaseType.OnFinish
    };
    public static readonly InteractionDef CraftUnfinished = new("CraftingUnfinishedAdvance", typeof(Interaction_AdvanceUnfinished))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Crafting,
        ToolUse = ToolUseDefOf.Carpentry,
        Range = InteractionRange.InteractionSpot,
        SkillIncrease = SkillIncreaseType.OnWorkApplied

    };
    public static readonly InteractionDef CraftUnfinishedBegin = new("CraftingUnfinished", typeof(Interaction_CommitUnfinished))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Crafting,
        ToolUse = ToolUseDefOf.Carpentry,
        Range = InteractionRange.InteractionSpot
    };
    public static readonly InteractionDef Deconstruct = new("Deconstructing", typeof(Interaction_Deconstruct))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Construction,
        ToolUse = ToolUseDefOf.Building
    };
    //public static readonly InteractionDef Drop = new("Dropping", typeof(InteractionThrow), null);
    public static readonly InteractionDef Depart = new("Departing", typeof(Interaction_Depart));
    public static readonly InteractionDef DepositResource = new("Depositing", typeof(Interaction_Deposit))
    {
        Animation = AnimationDefOf.TouchItem,
        Range = InteractionRange.Any
    };
    public static readonly InteractionDef Dig = new("Digging", typeof(Interaction_BreakBlock))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Digging,
        ToolUse = ToolUseDefOf.Digging
    };
    public static readonly InteractionDef Eat = new("Eat", typeof(Interaction_Eating))
    {
        BaseIncrement = 1,
    };
    public static readonly InteractionDef Equip = new("Equipping", typeof(Interaction_EquipLogic))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef Harvest = new("Harvesting", typeof(Interaction_HarvestLogic))
    {
        Animation = AnimationDefOf.Tool,
    };
    public static readonly InteractionDef Pay = new("Paying", typeof(Interaction_PayTransaction))
    {
        Animation = AnimationDefOf.TouchItem,
        Range = InteractionRange.Any
    };
    public static readonly InteractionDef Pick = new("Picking", typeof(Interaction_Haul))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef Place = new("Placing", typeof(Interaction_Place))
    {
        Animation = AnimationDefOf.TouchItem,
        //Range = InteractionRange.Any
    };
    public static readonly InteractionDef Plant = new("Planting", typeof(Interaction_Plant))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef Repair = new("Repairing", typeof(Interaction_Repair))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Tinkering
    };
    //public static readonly InteractionDef PayForBed = new("PayingForBed", typeof(InteractionPayForBed))
    //{
    //    Animation = AnimationDefOf.TouchItem,
    //    Controller = InteractionControllers.FirstContact,// new InteractionProgressFirstContact(),
    //    Range = InteractionRange.Any
    //};
    public static readonly InteractionDef RingUp = new("RingingUp", typeof(Interaction_RingUp))
    {
        Animation = AnimationDefOf.TouchItem,
        Range = InteractionRange.Any
    };
    public static readonly InteractionDef RingUpFinish = new("RingingUpFinish", typeof(InteractionRingUpTransactionFinish))
    {
        Animation = AnimationDefOf.TouchItem,
        Range = InteractionRange.Any
    };
    public static readonly InteractionDef SleepInBed = new("SleepInBed", typeof(Interaction_SleepInBed));
    public static readonly InteractionDef SleepOnGround = new("SleepOnGround", typeof(Interaction_SleepOnGround));
    public static readonly InteractionDef Store = new("Storing", typeof(InteractionStoreCarriedLogic))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef Swap = new("Swap", typeof(Interaction_SwapItem))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef Switch = new("Switch", typeof(Interaction_FlipSwitch))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef Till = new("Tilling", typeof(Interaction_Tilling))
    {
        Animation = AnimationDefOf.Tool,
        Skill = SkillDefOf.Argiculture,
        ToolUse = ToolUseDefOf.Argiculture
    };
    public static readonly InteractionDef ToggleDoor = new("ToggleDoor", typeof(Interaction_ToggleDoor));
    public static readonly InteractionDef TradeComplete = new("TradeComplete", typeof(Interaction_TradeComplete))
    {
        Animation = AnimationDefOf.ExtendArms,
        Range = InteractionRange.Any
    };
    public static readonly InteractionDef TradeOffer = new("TradeOffer", typeof(Interaction_TradeOffer))
    {
        Animation = AnimationDefOf.ExtendArms,
        Range = InteractionRange.Any
    };
    public static readonly InteractionDef Unequip = new("Unequipping", typeof(Interaction_Unequip))
    {
        Animation = AnimationDefOf.TouchItem,
    };
    public static readonly InteractionDef WaitingService = new("WaitService", typeof(Interaction_WaitingService));
    public static readonly InteractionDef WithdrawCash = new("Withdrawing", typeof(InteractionWithdrawCashOverflow))
    {
        Animation = AnimationDefOf.TouchItem,
    };

    static InteractionDefOf()
    {
        Def.Register(typeof(InteractionDefOf));
    }
}
