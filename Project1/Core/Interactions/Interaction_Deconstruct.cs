using Project1.Core.Simulation;

namespace Project1.Core.Interactions;

sealed class Interaction_Deconstruct : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.Internal;
    internal override void Execute(Interaction i)
        => WorldMutations.DeconstructBlock(i.Actor.Map, i.Target.Global);
}
