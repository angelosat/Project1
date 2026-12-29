using Project1.Core.Interactions;

namespace Project1.Core.Towns.Services.Repairing;

sealed class Interaction_RepairCustomer_WaitItemAvailable : InteractionWorker<InteractionContext_Customer>
{
    internal override IInteractionController Controller => InteractionControllers.ExternalFull;
    internal override bool HasSucceeded(Interaction i)
    {
        var reqid = i.Actor.CurrentPlan.ServiceRequest;
        var req = (ServiceRequest_Repair)i.Actor.Town.ServiceRequests.Get(reqid);
        var item = i.Actor.World.Resolve(req.Item);
        if (item.IsSpawned)
            return true;
        return false;
    }
}
