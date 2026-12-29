using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Interactions;
using Project1.Core.Legacy.Crafting;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Resources;
using System;

namespace Project1.Core.Systems.Crafting;

sealed class Interaction_AdvanceUnfinished : InteractionWorker<Interaction_AdvanceUnfinished.Context>
{
    internal override IInteractionController Controller => InteractionControllers.External;
    protected override void ApplyWork(Context ctx, int workAmount)
    {
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        var ctxTyped = (Context)ctx;
        ArgumentNullException.ThrowIfNull(ctxTyped.UnfinishedItem);
        ctxTyped.Assembly.ApplyDelta(workAmount, ctx.Actor);
    }
    protected override bool CanPerform(Context ctx)
        //=> ctx.Actor.Map.Town.Crafting.CanContinueItem(ctx.Actor, ((Context)ctx).UnfinishedComp);// .GetContract(ctx.Actor)?.IsValid ?? false;
        => ctx.Order.Pending;// .GetContract(ctx.Actor)?.IsValid ?? false;

    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient)
            return;
        var ctxTyped = (Context)i.Context;
        var unfinishedItem = ctxTyped.UnfinishedItem;
        //var orderId = unfinishedItem.GetComponent<UnfinishedItemComp>().OrderId;
        var orderId = actor.CurrentPlan.Order;
        var map = actor.Map;
        var creationReq = ctxTyped.UnfinishedComp.GetCreationRequest();
        var ctx = i.Context as Context;
        foreach (var pair in ctx.UnfinishedComp.MaterialBindings)
            creationReq.OverrideMaterial(pair.Key, pair.Value);
        var product = creationReq.Create();
        product.Author = actor;

        EntitySystem.Spawn(product, map, unfinishedItem.Global, unfinishedItem.Velocity);
        map.World.DisposeEntity(unfinishedItem);
        var order = map.Town.Crafting.Get(orderId);
        order.CompletedBy(actor);

        map.Town.Crafting.MarkCompleted(order, actor, product);

    }

    internal sealed class Context : InteractionContext
    {
        //internal IResourceView Assembly => field ??= this.UnfinishedItem.Resources.ViewOld(ResourceDefOf.Assembly);
        internal IResourceView Assembly => field ??= this.UnfinishedItem.Resources.View(ResourceDefOf.Assembly);
        internal CraftingOrder Order => field ??= this.Actor.Map.Town.Crafting.Get(this.Actor.CurrentPlan.Order);
        public override float ProgressBarPercentage => this.Assembly?.Percentage ?? 0;
        internal ResourcesComp Resources => field ??= this.UnfinishedItem?.GetComponent<ResourcesComp>();
        internal UnfinishedItemComp UnfinishedComp => field ??= this.UnfinishedItem?.GetComponent<UnfinishedItemComp>();
        internal Entity UnfinishedItem => field ??= this.Workstation.GetUnfinishedItem();
        internal BlockWorkstationComp Workstation => field ??= this.Target.Map.GetBlockEntity(this.Target.Global).Comps.GetComp<BlockWorkstationComp>();
    }
}
