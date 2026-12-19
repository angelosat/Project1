using Project1.Core.Entities;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Towns.Services.Shops;
using Project1.Framework;
using System;

namespace Project1.Core.Interactions;
sealed class InteractionPayTransaction : InteractionLogic
{
    sealed class Context : InteractionContext
    {
        internal ServiceRequest_Shop Transaction => field ??= this.Actor.Map.Town.Shops.GetTransaction(this.Actor);
        internal int? Price => field ??= this.Actor.World.Resolve(this.Transaction.Item).GetValueTotal();
        public override float ProgressBarPercentage => 0;
    }
    protected override InteractionContext CreateContextInt() => new Context();
    public override bool CanPerform(InteractionContext ctx) => !((Context)ctx).Transaction.IsFailed;
    public override bool CanFinish(InteractionContext ctx) => this.CanPerform(ctx);
    internal override void OnFinish(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        var global = ctx.Target.Global;
        var count = ctx.Count;
        var hauled = actor.Hauled;
        var typedCtx = (Context)ctx;
        ArgumentNullException.ThrowIfNull(hauled);
        if (hauled.Def != ItemDefOf.Coins || hauled.StackSize < typedCtx.Price)
            throw new InvalidOperationException(); // or cancel transaction safely
        InteractionHelpers.TryDepositCarriedItemInsideBlockOrSpawn(actor, global, count);
        actor.Map.Town.Shops.MarkPaid(actor, hauled);
    }
}
class InteractionSwapItemLogic : InteractionLogic
{
    //class Context : InteractionContext
    //{
    //    Cell _cachedCell;
    //    internal Cell Cell => _cachedCell ??= this.Target.Map.GetCell(this.Target.Global.Below());
    //}
    class Context : InteractionContext
    {
        IntVec3 CellGlobal => this.Target.Global.ToCell().Below;
        internal int CellIndex => this.CellGlobal.ToCellIndex();
        internal Chunk Chunk => field ??= this.Target.Map.GetChunk(this.CellGlobal);
    }
    protected override InteractionContext CreateContextInt() => new Context();
    //public override bool CanPerform(InteractionContext ctx) => ((Context)ctx).Cell.IsSolid();
    public override bool CanPerform(InteractionContext ctx) => ((Context)ctx).Chunk.IsSolid(((Context)ctx).CellIndex);

    public override bool CanFinish(InteractionContext ctx) => this.CanPerform(ctx);
    internal override void OnFinish(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        InteractionHelpers.TrySwapHauledItem(actor, ctx.Target.Entity, ctx.Count);
    }
}
class InteractionPlaceItemLogic : InteractionLogic
{
    //class Context : InteractionContext
    //{
    //    //Cell _cachedCell;
    //    //internal Cell Cell => _cachedCell ??= this.Target.Map.GetCell(this.Target.Global.Below());
    //    internal int CellIndex => this.Target.CellIndex.Value;
    //    internal Chunk Chunk => field ??= this.Target.Chunk;
    //}
    class Context : InteractionContext
    {
        IntVec3 CellGlobal => this.Target.Global.ToCell().Below;
        internal int CellIndex => this.CellGlobal.ToCellIndex();
        internal Chunk Chunk => field ??= this.Target.Map.GetChunk(this.CellGlobal);
    }
    protected override InteractionContext CreateContextInt() => new Context();
    //public override bool CanPerform(InteractionContext ctx) => ((Context)ctx).Cell.IsSolid();
    public override bool CanPerform(InteractionContext ctx) => ((Context)ctx).Chunk.IsSolid(((Context)ctx).CellIndex);
    public override bool CanFinish(InteractionContext ctx) => this.CanPerform(ctx);
    internal override void OnFinish(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        if (actor.Net.IsClient)
            return;
        var global = ctx.Target.Global;
        var count = ctx.Count;
        var hauled = actor.Hauled;
        ArgumentNullException.ThrowIfNull(hauled);
        if (count > hauled.StackSize)
            throw new Exception();
        InteractionHelpers.TryDepositCarriedItemInsideBlockOrSpawn(actor, global, count);
    }
}
class InteractionDepositLogic : InteractionLogic
{
    class Context : InteractionContext
    {
        //internal Cell Cell => field ??= this.Target.Map.GetCell(this.Target.Global.Below());
        IntVec3 CellGlobal => this.Target.Global.ToCell().Below;

        internal int CellIndex => this.CellGlobal.ToCellIndex();
        internal Chunk Chunk => field ??= this.Target.Map.GetChunk(this.CellGlobal);
    }
    protected override InteractionContext CreateContextInt() => new Context();
    //public override bool CanPerform(InteractionContext ctx) => ((Context)ctx).Cell.IsSolid();
    public override bool CanPerform(InteractionContext ctx) => ((Context)ctx).Chunk.IsSolid(((Context)ctx).CellIndex);

    public override bool CanFinish(InteractionContext ctx) => this.CanPerform(ctx);
    internal override void OnFinish(Interaction i)
    {
        InteractionHelpers.DepositResource(i);
    }
}
