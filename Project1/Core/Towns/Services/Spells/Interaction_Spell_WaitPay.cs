using Project1.Core.Interactions;
using Project1.Core.Systems.Trading;

namespace Project1.Core.Towns.Services.Spells;

sealed class Interaction_Spell_WaitPay : InteractionWorker<InteractionContext_Trade>
{
    internal override IInteractionController Controller => InteractionControllers.ExternalFull;
    internal override bool HasSucceeded(Interaction i)
        => Trade(i.Context).IsOffered;

    static TradeRuntime Trade(InteractionContext ctx) => ((InteractionContext_Trade)ctx).Trade;
}
