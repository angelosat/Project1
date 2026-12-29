using Project1.Core.Interactions;
using Project1.Core.Systems.Ownership;
using System;

namespace Project1.Core.Towns.Services.Repairing;

sealed class Interaction_Vendor_WaitPayment : InteractionWorker<InteractionContext_Vendor>
{
    internal override IInteractionController Controller => InteractionControllers.ExternalFull;
    internal override bool HasSucceeded(Interaction i)
    {
        var typed = (InteractionContext_Vendor)i.Context;

        //if (i.Actor.World.Get(typed.Request.Money)?.IsSpawned ?? false)
        //    return true;
        //return false;

        var money = i.Actor.World.Resolve(typed.Request.Money);
        if (money is null)
            return false;
        if (money.IsOwned)
            throw new InvalidOperationException("money entity shouldn't have ended up on the counter without its owner set to null");
        //return false;
        if (!money.IsSpawned)
            return false;
        return true;
    }
    internal override void OnStart(Interaction i)
    {
        if (i.Actor.Net.IsClient)
            return;
        var typed = (InteractionContext_Vendor)i.Context;
        typed.Request.MarkVendorWaitingPayment();
    }
}
