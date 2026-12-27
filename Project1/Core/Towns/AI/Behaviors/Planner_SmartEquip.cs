using Project1.Core.AI;
using Project1.Core.AI.Behaviors;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems;
using Project1.Core.Systems.Inventory;

namespace Project1.Core.Towns.AI.Behaviors;

internal sealed class Planner_SmartEquip : Planner
{
    protected override Plan TryPlan(Actor actor)
    {
        var result = SmartEquipSystem.EvaluateEquipmentChangeNew(actor);
        if (result.ItemId != EntityRefId.Null)
        {
            var item = actor.World.Resolve(result.ItemId);
            if (result.Delta > 0)
                return new Plan(PlanDefOf.Equip, new InteractionTarget(item)) { Continuation = PlanContinuationPolicy.Yield };
            else if (result.Delta < 0)
                return new Plan(PlanDefOf.Unequip, new InteractionTarget(item)) { Continuation = PlanContinuationPolicy.Yield };
        }


        // evaluate if there's an item to be moved from inventory to the haul/carry slot
        var manager = actor.ItemPreferences;
        (Entity item, float score) best = default;
        foreach (var item in actor.Inventory.Contents)
        {
            var score = manager.GetTotalSituationalScoreForNew(item);
            if (score <= 0)
                continue;
            if (score < best.score)
                continue;
            best.item = item;
            best.score = score;
        }
        if (best.item is not null)
        {
            // first check if there's already an irrelevant carried item and place it down,
            // or return and let the fallback planner place it down?
            if (actor.Hauled is Entity carried)
            {
                //return null;
                return new Plan(PlanDefOf.GoPlace, new InteractionTarget(actor.Map, actor.Cell));
            }
            return new Plan(PlanDefOf.RetrieveFromInventory, best.item) { Continuation = PlanContinuationPolicy.Yield };
        }
        // evaluate whether the item in the haul slot should be stored in the inventory
        return null;
    }
}
