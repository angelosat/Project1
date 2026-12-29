using Project1.Core.Blocks;
using Project1.Core.Simulation;

namespace Project1.Core.Interactions;

sealed class Interaction_BreakBlock : InteractionWorker<Interaction_BreakBlock.Context>
{
    internal override IInteractionController Controller => InteractionControllers.External;
    protected override void ApplyWork(Context ctx, int workAmount)
        => ctx.Actor.Map!.ApplyBlockDamage(ctx.Target.Global, -workAmount);

    internal sealed class Context : InteractionContext
    {
        internal IBlockHealth BlockHealth => field ??= this.Actor.Map.GetBlockHealth(this.Target.Global);
        internal BlockDef InitialBlock => field ??= this.Query.Block.BlockDef;
        public override float ProgressBarPercentage => (1 - this.BlockHealth?.HealthPercentage) ?? 0;
        internal MapQuery Query => field ??= new MapQuery(this.Actor.Map, this.Target.Global);
    }
}
