using Project1.Core.Interactions;
using Project1.Core.Systems.Resources;

namespace Project1.Core.Towns.Services.Spells;

sealed class Interaction_Spell_Customer : InteractionWorker<InteractionContext_Healing>
{
    internal override IInteractionController Controller => InteractionControllers.ExternalFull;
    internal override bool HasFailed(Interaction i)
    {
        if (i.Actor.Resources.GetPercentage(ResourceDefOf.Patience) <= 0)
            return true;
        return false;
    }
    internal override void OnStart(Interaction i)
    {
        if (i.Actor.Net.IsClient)
            return;
        var typedCtx = (InteractionContext_Healing)i.Context;
        typedCtx.Manager.MarkTargetReady(i.Actor);
    }
    internal override void OnTick(Interaction i)
        => i.Actor.Resources.ApplyAccumulatorDelta(ResourceDefOf.Patience, -.01f);
}
