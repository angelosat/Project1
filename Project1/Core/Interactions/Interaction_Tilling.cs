using Project1.Core.Blocks;
using Project1.Core.Simulation;

namespace Project1.Core.Interactions;

sealed class Interaction_Tilling : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.Internal;
    internal override int CalculateMax(InteractionContext ctx) => 5;//0;
    internal override bool CanFinish(InteractionContext ctx) => this.CanPerform(ctx);
    internal override bool CanPerform(InteractionContext ctx)
    {
        var actor = ctx.Actor;
        var target = ctx.Target;
        var manager = actor.Map.Town.GrowingManager;
        var result = manager.IsValidTillingTarget(target.Global);
        return result;
    }
    internal override void OnSuccess(Interaction i)
    {
        var map = i.Actor.Map;
        var global = i.Target.Global;
        var material = map.GetMaterial(global, out _, out _);
        MapEditSystem.Paint(MapEditContext.Simulation, map, [global], BlockDefOf.Farmland, material, 0, 0, 0);
    }
    internal override void OnStart(Interaction i)
    {
        i.Progress.SetMax(5);
    }
    internal override void OnWorkAdded(Interaction i, int delta)
    {
        var target = i.Context.Target;
        var map = target.Map;
        i.Context.Target.Map.Events.Post(new BlockDamagedEvent(map, target.Global, 0));
    }
}
