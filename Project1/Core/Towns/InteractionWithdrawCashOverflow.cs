using Project1.Core.Blocks.Comps;
using Project1.Core.Entities;
using Project1.Core.Interactions;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Resources;

namespace Project1.Core.Towns;

sealed class InteractionWithdrawCashOverflow : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient)
            return;
        var map = actor.Map;
        var be = map.GetBlockEntity(i.Target.Global);
        var comp = be.GetComp<BlockResourcesComp>();
        var overflow = (int)comp.GetOverflow(ResourceDefOf.Cash);
        var coins = ItemDefOf.Coins.Create(null, overflow);
        //map.World.Register(coins);
        EntitySystem.Register(coins, map.World);
        actor.Inventory.HaulNew(coins, coins.StackSize);
        comp.SetToMax(ResourceDefOf.Cash);
    }
}
