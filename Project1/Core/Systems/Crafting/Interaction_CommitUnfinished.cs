using Microsoft.Xna.Framework;
using Project1.Core.Animations;
using Project1.Core.Blocks;
using Project1.Core.Interactions;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Tools;
using Project1.Framework;
using System.Linq;

namespace Project1.Core.Systems.Crafting;

sealed class Interaction_CommitUnfinished : InteractionWorker<Interaction_CommitUnfinished.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    protected override bool CanPerform(Context ctx) => ctx.Workstation.IngredientsInPlace(ctx.Actor.CurrentPlan.TargetsA);

    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient)
            return;
        var plan = actor.CurrentPlan;
        var orderId = plan.Order;
        var order = actor.Map.Town.Crafting.Get(orderId);
        var ctx = (Context)i.Context;

        var workstationCell = i.Target;
        var map = actor.Map;
        //var ingredients = CraftingSystem.GetIngredientMapping(order.ProductDef, plan.TargetsA.Select(t => t.Entity));
        var ingredients = order.WorkstationCapability.Worker.GetIngredientMapping(order.ProductDef, plan.TargetsA.Select(t => t.Entity));
        var item = ToolSystem.CreateUnfinishedItem(
            actor,
            order,
            ingredients[BoneDefOf.ToolHandle].Body.Material,
            ingredients[BoneDefOf.ToolHead].Body.Material);

        foreach (var ingredient in ingredients.Values)
            map.World.DisposeEntity(ingredient);


        item.Author = actor;
        EntitySystem.Spawn(item, map, workstationCell.Global.Above(), Vector3.Zero);

        map.Town.Crafting.BindUnfinishedItem(actor, order, item);
    }

    internal sealed class Context : InteractionContext
    {
        internal BlockWorkstationComp Workstation => field ??= this.Target.Map.GetBlockEntity(this.Target.Global).Comps.GetComp<BlockWorkstationComp>();
    }
}
