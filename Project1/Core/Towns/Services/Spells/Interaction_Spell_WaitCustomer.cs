using Project1.Core.Interactions;

namespace Project1.Core.Towns.Services.Spells;

sealed class Interaction_Spell_WaitCustomer : InteractionWorker<InteractionContext_Healing>
{
    internal override IInteractionController Controller => InteractionControllers.ExternalFull;
    internal override bool HasSucceeded(Interaction i)
        => Request(i.Context).IsTargetReady;
    internal override void OnStart(Interaction i)
    {
        if (i.Actor.Net.IsClient)
            return;
        var typedCtx = (InteractionContext_Healing)i.Context;
        typedCtx.Manager.MarkCasterReady(i.Actor);
    }

    static ServiceRequest_Spell Request(InteractionContext ctx) => ((InteractionContext_Healing)ctx).RequestByCaster;
}
