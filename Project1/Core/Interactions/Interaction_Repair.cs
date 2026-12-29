using Project1.Core.Systems.Resources;

namespace Project1.Core.Interactions;

sealed class Interaction_Repair : InteractionWorker<Interaction_Repair.Context>
{
    internal override IInteractionController Controller => InteractionControllers.External;
    internal override void OnWorkAdded(Interaction i, int delta)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient) return;
        var ctx = (Context)i.Context;
        ctx.Durability.ApplyDelta(100, ctx.Actor);
    }

    internal sealed class Context : InteractionContext
    {
        internal IResourceView Durability => field ??= this.Target.Object.Resources.View(ResourceDefOf.Durability);
        public override float ProgressBarPercentage => this.Durability.Percentage;
    }
}
