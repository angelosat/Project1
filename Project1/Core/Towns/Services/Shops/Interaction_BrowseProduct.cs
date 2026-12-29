using Project1.Core.Interactions;
using System;

namespace Project1.Core.Towns.Services.Shops;

sealed class Interaction_BrowseProduct : InteractionWorker<Interaction_BrowseProduct.Context>
{
    internal override IInteractionController Controller => InteractionControllers.Timed;
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient)
            return;
        var item = i.Target.Entity;
        var typedCtx = (Context)i.Context;
        var list = typedCtx.ShoppingList;
        var result = list.GetCachedResult(item);
        actor.AI.State.Knowledge.RegisterNew(item, result);
        if (result.Roles.Length == 0)
            return;
        var maxScore = (int)list.GetInterest(item);
        ArgumentOutOfRangeException.ThrowIfNegative(maxScore);
        list.Register(item, maxScore);
        actor.AI.State.Log.Write($"Browsed: {item.RefId}: {item.Name} interest: {maxScore}");
    }
    internal override void OnTick(Interaction i)
        => ((Context)i.Context).ShoppingList.AddInterestPercentage(i.Target.Entity, 1f / i.Progress.Max);

    internal sealed class Context : InteractionContext
    {
        internal ShoppingList ShoppingList => field ??= this.Actor.ShoppingList;
    }
}
