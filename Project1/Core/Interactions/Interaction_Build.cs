using Project1.Core.Blocks;
using Project1.Core.Systems.Construction;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Interactions;

sealed class Interaction_Build : InteractionWorker<Interaction_Build.Context>
{
    internal override IInteractionController Controller => InteractionControllers.External;

    protected override void ApplyWork(Context ctx, int workAmount)
    {
        //ctx.CachedComp.Advance(workAmount);
        ConstructionSystem.AddWork(ctx.CachedComp, workAmount);
        //if (ctx.CachedComp.IsFinished && ctx.Actor.Net.IsServer)
        //if (ctx.CachedComp.IsFinished)
        //    ConstructionSystem.Complete(ctx.CachedComp);
    }
    protected override IEnumerable<string> Errors(Context ctx)
    {
        var actor = ctx.Actor;
        var target = ctx.Target;
        if (!actor.Map.Town.ConstructionsManager.IsDesignatedConstruction(target.Global))
            yield return $"{target} is not a construction (INTERACTION)";
    }
    protected override bool CanFinish(Context ctx)
    {
        var target = ctx.Target;
        var comp = ctx.CachedComp;
        if (comp.Parent.CellsOccupied.Any(c => comp.Parent.Map.GetEntitiesAt(c).Any()))
            return false;
        return true;
    }
    protected override bool CanPerform(Context ctx)
    {
        var target = ctx.Target;
        var comp = ctx.CachedComp;
        if (comp.Map is null)
            return false;
        var manager = comp.Parent.Map.Town.ConstructionsManager;
        if (comp.Parent.CellsOccupied.Any(c => !manager.IsSupported(c)))
            return false;
        return true;
    }

    internal sealed class Context : InteractionContext
    {
        public BlockConstructionComp CachedComp => field ??= this.Target.Map.GetBlockEntity(this.Target.Global).Comps.GetComp<BlockConstructionComp>();
        public override float ProgressBarPercentage => this.CachedComp.Progress.Percentage;
    }
}
