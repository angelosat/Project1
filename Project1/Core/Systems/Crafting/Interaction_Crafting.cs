using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Interactions;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Skills;
using Project1.Framework;
using System.Linq;

namespace Project1.Core.Systems.Crafting;

sealed class Interaction_Crafting : InteractionWorker<Interaction_Crafting.Context>
{
    internal override IInteractionController Controller => InteractionControllers.Internal;
    protected override bool CanFinish(Context ctx) => this.CanPerform(ctx);
    protected override bool CanPerform(Context ctx) => ctx.Comp.IngredientsInPlace(ctx.Actor.CurrentPlan.TargetsA);

    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient)
            return;
        var map = actor.Map!;
        var plan = actor.CurrentPlan;
        var orderid = plan.Order;
        var order = map.Town.Crafting.Get(orderid);
        var workstation = i.Target;

        // consume fuel
        if (!order.TryConsumeFuel())
            return;
        var ingredients = plan.TargetsA.Select(t => t.Entity);

        //var product = order.WorkstationCapability.Worker.CreateProduct(actor, order, ingredients);
        var product = order.CreateProduct(actor, ingredients);
        //var product = map.Town.Crafting.CreateProductFromOrder(actor, order, ingredients);
        EntitySystem.Register(product, map.World);
        EntitySystem.Spawn(product, map, workstation.Global.Above(), Vector3.Zero);
        //order.CompletedBy(actor);
        map.Town.Crafting.MarkCompleted(order, actor, product);
    }

    internal sealed class Context : InteractionContext
    {
        public BlockWorkstationComp Comp => field ??= this.Target.Map.GetBlockEntity(this.Target.Global).Comps.GetComp<BlockWorkstationComp>();
        internal CraftingOrder Order => field ??= this.Actor.Map.Town.Crafting.Get(this.Actor.CurrentPlan.Order);
        public override float ProgressBarPercentage => this.Actor.Work.Interaction.ProgressPercentage;
        public override SkillDef Skill => field ??= this.Order.WorkstationCapability.Worker.CraftingSkill;
    }
}
