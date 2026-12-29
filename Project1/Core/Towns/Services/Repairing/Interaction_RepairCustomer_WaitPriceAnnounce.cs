using Project1.Core.Interactions;
using Project1.Core.Systems.Resources;

namespace Project1.Core.Towns.Services.Repairing;

sealed class Interaction_RepairCustomer_WaitPriceAnnounce : InteractionWorker<InteractionContext_Customer>
{
    internal override IInteractionController Controller => InteractionControllers.ExternalFull;
    internal override bool HasFailed(Interaction i)
        => i.Actor.Resources.GetPercentage(ResourceDefOf.Patience) <= 0;
    internal override bool HasSucceeded(Interaction i)
    {
        //var req = (ServiceRequest_Repair)i.Actor.CurrentPlan.ServiceRequest;
        var reqid = i.Actor.CurrentPlan.ServiceRequest;
        var req = (ServiceRequest_Repair)i.Actor.Town.ServiceRequests.Get(reqid);
        if (req.IsVendorWaitingPayment)
            return true;
        return false;
    }
    internal override void OnTick(Interaction i)
        => i.Actor.Resources.ApplyAccumulatorDelta(ResourceDefOf.Patience, -.01f);
}
