using Project1.Core.Entities.Actors;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Project1.Core.Interactions;

public abstract class InteractionWorker
{
    protected virtual InteractionContext CreateContext() => new();
    internal abstract IInteractionController Controller { get; }
    internal virtual void ApplyWork(InteractionContext ctx, int workAmount) { }
    internal virtual int CalculateMax(InteractionContext ctx) => 100;
    internal virtual bool CanFinish(InteractionContext ctx) => this.CanPerform(ctx);
    internal virtual bool CanPerform(InteractionContext ctx) { return true; }
    //internal virtual void OnToolContact(InteractionContext ctx, int workAmount) { }
    internal InteractionContext CreateContext(Actor actor, InteractionTarget target, int count)
    {
        var ctx = this.CreateContext();
        ctx.Actor = actor;
        ctx.Target = target;
        ctx.Count = count;
        return ctx;
    }
    internal virtual string GetLabel(Interaction i) => i.Def.LabelReadable;
    internal virtual bool HasFailed(Interaction i) => false;
    internal virtual bool HasSucceeded(Interaction i) => i.Progress.Percentage >= 1;
    internal virtual void OnAnimationHook(Interaction i) { }
    internal virtual void OnFailure(Interaction i) { }
    internal virtual void OnSuccess(Interaction i) { }
    internal virtual void OnStart(Interaction i) { }
    //internal virtual void OnSuccess(Interaction i) { }
    internal virtual void OnTick(Interaction i) { }
    internal virtual void OnWorkAdded(Interaction i, int delta) { }
    internal virtual bool WillFinish(InteractionContext ctx, int workAmount) { return true; }

    internal virtual IEnumerable<string> Errors(InteractionContext context) { yield break; }
}
internal abstract class InteractionWorker<T> : InteractionWorker where T : InteractionContext, new()
{
    //protected virtual void OnToolContact(T ctx, int workAmount)
    //    => this.ApplyWork(ctx, workAmount);
    protected virtual void ApplyWork(T ctx, int workAmount) { }
    protected virtual int CalculateMax(T ctx) => 100;
    protected virtual bool CanFinish(T ctx) => this.CanPerform(ctx);
    protected virtual bool CanPerform(T ctx) => true;
    protected sealed override InteractionContext CreateContext() => new T();
    protected virtual bool WillFinish(T ctx, int workAmount) => true;
    protected virtual IEnumerable<string> Errors(T ctx) { yield break; }
    internal sealed override void ApplyWork(InteractionContext ctx, int workAmount)
        => this.ApplyWork((T)ctx, workAmount);
    internal sealed override int CalculateMax(InteractionContext ctx)
        => this.CalculateMax((T)ctx);
    internal sealed override bool CanFinish(InteractionContext ctx)
        => this.CanFinish((T)ctx);
    internal sealed override bool CanPerform(InteractionContext ctx)
        => this.CanPerform((T)ctx);
    internal sealed override bool WillFinish(InteractionContext ctx, int workAmount)
        => this.WillFinish((T)ctx, workAmount);
    internal sealed override IEnumerable<string> Errors(InteractionContext context)
        => this.Errors((T)context);
    //internal override void OnToolContact(InteractionContext ctx, int workAmount)
    //    => this.OnToolContact((T)ctx, workAmount);
}