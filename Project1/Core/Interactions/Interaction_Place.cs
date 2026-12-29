using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Inventory;
using Project1.Framework;
using System;

namespace Project1.Core.Interactions;

sealed class Interaction_Place : InteractionWorker<Interaction_Place.Context>
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    protected override bool CanFinish(Context ctx) => this.CanPerform(ctx);
    protected override bool CanPerform(Context ctx) => ctx.Chunk.IsSolid(ctx.CellIndex);

    internal override void OnSuccess(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        //if (actor.Net.IsClient)
        //    return;
        var global = ctx.Target.Global;
        var count = ctx.Count;
        var hauled = actor.Hauled;
        ArgumentNullException.ThrowIfNull(hauled);
        if (count > hauled.StackSize)
            throw new Exception();
        InteractionHelpers.TryDepositCarriedItemInsideBlockOrSpawn(actor, global, count);
    }

    internal sealed class Context : InteractionContext
    {
        IntVec3 CellGlobal => this.Target.Global.ToCell().Below;
        internal int CellIndex => this.CellGlobal.ToCellIndex();
        internal Chunk Chunk => field ??= this.Target.Map!.GetChunk(this.CellGlobal);
    }
}
//class InteractionPlaceItemLogic : InteractionLogic
//{
//    public override bool CanFinish(InteractionContext ctx) => this.CanPerform(ctx);
//    public override bool CanPerform(InteractionContext ctx) => ((Context)ctx).Chunk.IsSolid(((Context)ctx).CellIndex);

//    protected override InteractionContext CreateContextInt() => new Context();

//    internal override void OnFinish(Interaction i)
//    {
//        var ctx = i.Context;
//        var actor = ctx.Actor;
//        if (actor.Net.IsClient)
//            return;
//        var global = ctx.Target.Global;
//        var count = ctx.Count;
//        var hauled = actor.Hauled;
//        ArgumentNullException.ThrowIfNull(hauled);
//        if (count > hauled.StackSize)
//            throw new Exception();
//        InteractionHelpers.TryDepositCarriedItemInsideBlockOrSpawn(actor, global, count);
//    }

//    class Context : InteractionContext
//    {
//        IntVec3 CellGlobal => this.Target.Global.ToCell().Below;
//        internal int CellIndex => this.CellGlobal.ToCellIndex();
//        internal Chunk Chunk => field ??= this.Target.Map.GetChunk(this.CellGlobal);
//    }
//}
