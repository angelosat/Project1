using Project1.Core.Simulation;

namespace Project1.Core.Interactions
{
    class InteractionDeconstructLogic : InteractionWorker
    {
        internal override void Execute(Interaction i)
            => WorldMutations.DeconstructBlock(i.Actor.Map, i.Target.Global);
    }
}
