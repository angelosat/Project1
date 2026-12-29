using Project1.Core.Blocks;
using Project1.Core.Blocks.Construction;
using Project1.Core.Simulation;
using Project1.Core.Systems.Construction;
using System.Linq;

namespace Project1.Core.Interactions;

sealed class Interaction_Build : InteractionWorker<Interaction_Build.Context>
{
    internal override IInteractionController Controller => InteractionControllers.External;
    protected override void ApplyWork(Context ctx, int workAmount)
    {
        ctx.CachedComp.Advance(workAmount);
        //if (ctx.CachedComp.IsFinished && ctx.Actor.Net.IsServer)
        //    Complete(ctx.CachedComp);
        if (ctx.CachedComp.IsFinished && ctx.Actor.Net.IsServer)
            ConstructionSystem.Complete(ctx.CachedComp);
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

    static void Complete(BlockConstructionComp comp)
    {
        var map = comp.Map;
        //map.Events.Post(new ConstructionFinishedEvent(comp));
        ConstructionSystem.Complete(comp);
        var origin = comp.Parent.OriginGlobal;
        var args = comp.Args;

        MapEditSystem.Paint(MapEditContext.Simulation, map, [origin], args.BlockDef, args.Material, 0, 0, args.Orientation);
        if (map.GetBlockEntity(origin) is BlockEntity newBuilding)
            newBuilding.GetComp<BlockBuildingComp>().SetIngredient(args.Refinement, args.Amount);
    }

    internal sealed class Context : InteractionContext
    {
        BlockConstructionComp _cachedComp;

        public BlockConstructionComp CachedComp => this._cachedComp ??= this.Target.Map.GetBlockEntity(this.Target.Global).Comps.GetComp<BlockConstructionComp>();
        public override float ProgressBarPercentage => this.CachedComp.Progress.Percentage;
    }
}
