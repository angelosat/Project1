using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using System;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors;

public class BehaviorExecutePlanNew : BehaviorExecutePlan
{
    public override object Clone()
    {
        throw new NotImplementedException();
    }
    public override bool CommitReservations()
        => this.ReserveAll();
    //public sealed override BehaviorState Tick(Actor parent, AIState state)
    //{
    //    if (this.Plan.IsCancelled)
    //    {
    //        //parent.Work.Task?.Abort();
    //        return BehaviorState.Fail;
    //    }
    //    if (this.HasFailedOrEnded())
    //        return BehaviorState.Fail;
    //    var current = this.CachedBehaviors[this.CurrentStepIndex];
    //    if (current is not null)
    //    {
    //        var result = current.Tick(parent, state);
    //        this.Plan.TicksCounter++;

    //        switch (result)
    //        {
    //            case BehaviorState.Running:
    //                if (this.ShouldAbort())
    //                    return BehaviorState.Fail;
    //                if (current.HasFailedOrEnded())   // have this here or before the switch block?
    //                    return BehaviorState.Fail;
    //                return BehaviorState.Running;

    //            case BehaviorState.Success:
    //                this.IncrementStep();
    //                var hasNext = this.CachedBehaviors.Count > this.CurrentStepIndex;

    //                if (!hasNext)
    //                    return BehaviorState.Success;

    //                return BehaviorState.Running;

    //            case BehaviorState.Fail:
    //                return BehaviorState.Fail;
    //        }
    //    }
    //    return BehaviorState.Success;
    //}

    protected override IEnumerable<Behavior> GetSteps()
    {
        var endMode = this.Plan.Def.Interaction.Range switch
        {
            InteractionRange.Touching => PathEndMode.Touching,
            InteractionRange.Exact => PathEndMode.Exact,
            InteractionRange.Any => PathEndMode.Any,
            InteractionRange.InteractionSpot => PathEndMode.InteractionSpot,
            InteractionRange.None => null,
            _ => throw new NotImplementedException(),
        };

        if (endMode is not null)
            yield return new BehaviorResolvePath(endMode)
                //.FailOnInvalidInteraction(this.Actor, this.Plan)
                ;

        yield return new BehaviorResolveInteraction();
    }
    protected sealed override bool ShouldAbort()
    {
        if (!this.Plan.IsStillValid())
            return true;
        return this.ShouldAbortInternal();
    }
    protected virtual bool ShouldAbortInternal() => false;

    //internal bool Reserve(TargetIndex index)
    //{
    //    var singleTarget = this.Plan.GetTarget(index);
    //    var amountSpecified = this.Plan.GetAmount(index);
    //    var amountToReserve = singleTarget.Type switch
    //    {
    //        TargetType.Entity => amountSpecified > 0 ? amountSpecified : singleTarget.Object.StackSize,
    //        _ => 1
    //    };
    //    return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, this.Plan.GetTarget(index), amountToReserve);
    //}
    //internal bool Reserve(TargetIndex index, int amount)
    //{
    //    return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, this.Plan.GetTarget(index), amount);
    //}
    //internal bool Reserve(InteractionTarget target, int amount = -1)
    //{
    //    return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, target, amount);
    //}
    //internal bool Reserve(IntVec3 global)
    //{
    //    return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, new InteractionTarget(this.Actor.Map, global), 1);
    //}
    //internal bool ReserveAll()
    //{
    //    return
    //        this.ReserveAll(TargetIndex.A) &&
    //        this.ReserveAll(TargetIndex.B) &&
    //        this.ReserveAll(TargetIndex.C);
    //}
    //internal bool ReserveAll(TargetIndex sourceIndex)
    //{
    //    if (this.Plan.GetTarget(sourceIndex) is InteractionTarget singleTarget &&
    //        singleTarget != InteractionTarget.Null)
    //    {
    //        var amountSpecified = this.Plan.GetAmount(sourceIndex);
    //        var amountToReserve = singleTarget.Type switch
    //        {
    //            TargetType.Entity => amountSpecified > 0
    //                ? amountSpecified
    //                : singleTarget.Object.StackSize,
    //            _ => 1
    //        };

    //        if (!ReservationSystem.Reserve(
    //            this.Actor,
    //            this.Plan,
    //            singleTarget,
    //            amountToReserve))
    //            return false;
    //    }

    //    var targets = this.Plan.GetTargetQueue(sourceIndex);
    //    var amounts = this.Plan.GetAmountQueue(sourceIndex);

    //    if (targets.Count != amounts.Count)
    //        throw new InvalidOperationException("Target and amount queues have different lengths.");

    //    for (int i = 0; i < targets.Count; i++)
    //    {
    //        if (!ReservationSystem.Reserve(
    //            this.Actor,
    //            this.Plan,
    //            targets[i],
    //            amounts[i]))
    //            return false;
    //    }

    //    return true;
    //}
}
public abstract class PlanExecutor : Behavior
{
    public abstract bool CommitReservations();
}


//using Project1.Core.AI.Behaviors.NodeTypes;
//using Project1.Core.AI.Behaviors.Pathing;
//using Project1.Core.Entities;
//using Project1.Core.Entities.Actors;
//using Project1.Core.Interactions;
//using Project1.Core.Systems.Reservations;
//using Project1.Framework;
//using Project1.Framework.Serialization;
//using System;
//using System.Collections.Generic;

//namespace Project1.Core.AI.Behaviors;

//public class BehaviorExecutePlanNew : PlanExecutor
//{
//    List<Behavior> _CachedBehaviors;
//    int CurrentStepIndex;
//    public bool Finished;

//    public BehaviorExecutePlanNew()
//    {

//    }

//    List<Behavior> CachedBehaviors
//    {
//        get
//        {
//            if (this._CachedBehaviors is null)
//            {
//                this._CachedBehaviors = [];
//                foreach (var bhav in this.GetSteps())
//                {
//                    bhav.Actor = this.Actor;
//                    this._CachedBehaviors.Add(bhav);
//                }
//            }
//            return this._CachedBehaviors;
//        }
//    }
//    Behavior CurrentBehavior => this.CachedBehaviors[this.CurrentStepIndex];

//    public override object Clone()
//    {
//        throw new NotImplementedException();
//    }
//    public override bool CommitReservations()
//        => this.ReserveAll();
//    public void JumpTo(Behavior bhav)
//    {
//        this.CurrentStepIndex = this.CachedBehaviors.IndexOf(bhav); //because it's increased by one 
//    }
//    public sealed override BehaviorState Tick(Actor parent, AIState state)
//    {
//        if (this.Plan.IsCancelled)
//        {
//            //parent.Work.Task?.Abort();
//            return BehaviorState.Fail;
//        }
//        if (this.HasFailedOrEnded())
//            return BehaviorState.Fail;
//        var current = this.CachedBehaviors[this.CurrentStepIndex];
//        if (current is not null)
//        {
//            var result = current.Tick(parent, state);
//            this.Plan.TicksCounter++;

//            switch (result)
//            {
//                case BehaviorState.Running:
//                    if (current.HasFailedOrEnded() || this.ShouldAbort())   // have this here or before the switch block?
//                        return BehaviorState.Fail;
//                    return BehaviorState.Running;

//                case BehaviorState.Success:
//                    this.NextBehavior();
//                    var hasNext = this.CachedBehaviors.Count > this.CurrentStepIndex;

//                    if (!hasNext)
//                        return BehaviorState.Success;

//                    this.CachedBehaviors[this.CurrentStepIndex].PreInitAction();
//                    return BehaviorState.Running;

//                case BehaviorState.Fail:
//                    return BehaviorState.Fail;
//            }
//        }
//        return BehaviorState.Success;
//    }
//    public override (BehaviorState result, Behavior source) TickNew(Actor parent, AIState state)
//    {
//        var current = this.CachedBehaviors[this.CurrentStepIndex];
//        var result = this.Tick(parent, state);
//        return (result, current);
//    }

//    protected override void AddSaveData(SaveTag tag)
//    {
//        base.AddSaveData(tag);
//        tag.Add(this.CurrentStepIndex.Save("CurrentStep"));
//    }
//    protected sealed override bool ShouldAbort()
//    {
//        if (!this.Plan.IsStillValid())
//            return true;
//        return this.ShouldAbortInternal();
//    }
//    protected virtual bool ShouldAbortInternal() => false;

//    internal override void Load(SaveTag tag)
//    {
//        base.Load(tag);
//        var currentStep = tag.GetValue<int>("CurrentStep");
//        this.CurrentStepIndex = currentStep;
//    }
//    internal override void MapLoaded(Actor parent)
//    {
//        this.Actor = parent;
//        this.Plan.MapLoaded(parent);
//    }
//    internal override void ObjectLoaded(GameObject parent)
//    {
//        this.Actor = parent as Actor;
//        this.CurrentBehavior.ObjectLoaded(parent);
//    }
//    //internal bool ReserveAll(TargetIndex sourceIndex)
//    //{
//    //    /// TODO: interperet amount by target type:
//    //    /// for entities do if -1 then amount = entity.stacksize
//    //    /// for intvec3 and blockentities, do amount  = 1
//    //    //if (this.Plan.GetTarget(sourceIndex) is InteractionTarget singleTarget && singleTarget != InteractionTarget.Null)
//    //    //{
//    //    //    var amountSpecified = this.Plan.GetAmount(sourceIndex);
//    //    //    var amountToReserve = singleTarget.Type switch
//    //    //    {
//    //    //        TargetType.Entity => amountSpecified > 0 ? amountSpecified : singleTarget.Object.StackSize,
//    //    //        _ => 1
//    //    //    };
//    //    //    this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, singleTarget, amountToReserve);
//    //    //}
//    //    if (this.Plan.GetTarget(sourceIndex) is InteractionTarget singleTarget && singleTarget != InteractionTarget.Null)
//    //    {
//    //        var amountSpecified = this.Plan.GetAmount(sourceIndex);
//    //        var amountToReserve = singleTarget.Type switch
//    //        {
//    //            TargetType.Entity => amountSpecified > 0
//    //                ? amountSpecified
//    //                : singleTarget.Object.StackSize,
//    //            _ => 1
//    //        };
//    //        if (!ReservationSystem.Reserve(this.Actor,
//    //                                       this.Plan,
//    //                                       singleTarget,
//    //                                       amountToReserve))
//    //            return false;
//    //    }
//    //    var targets = this.Plan.GetTargetQueue(sourceIndex);
//    //    var amounts = this.Plan.GetAmountQueue(sourceIndex);
//    //    var count = targets.Count;
//    //    if (count != amounts.Count)
//    //        throw new Exception();
//    //    for (int i = 0; i < count; i++)
//    //    {
//    //        var target = targets[i];
//    //        var amount = amounts[i];
//    //        if (!this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, target, amount))
//    //            return false;
//    //    }
//    //    return true;
//    //}
//    internal bool Reserve(TargetIndex index)
//    {
//        var singleTarget = this.Plan.GetTarget(index);
//        var amountSpecified = this.Plan.GetAmount(index);
//        var amountToReserve = singleTarget.Type switch
//        {
//            TargetType.Entity => amountSpecified > 0 ? amountSpecified : singleTarget.Object.StackSize,
//            _ => 1
//        };
//        return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, this.Plan.GetTarget(index), amountToReserve);
//    }
//    internal bool Reserve(TargetIndex index, int amount)
//    {
//        return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, this.Plan.GetTarget(index), amount);
//    }
//    internal bool Reserve(InteractionTarget target, int amount = -1)
//    {
//        return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, target, amount);
//    }
//    internal bool Reserve(IntVec3 global)
//    {
//        return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, new InteractionTarget(this.Actor.Map, global), 1);
//    }
//    internal bool ReserveAll()
//    {
//        return
//            this.ReserveAll(TargetIndex.A) &&
//            this.ReserveAll(TargetIndex.B) &&
//            this.ReserveAll(TargetIndex.C);
//    }
//    internal bool ReserveAll(TargetIndex sourceIndex)
//    {
//        if (this.Plan.GetTarget(sourceIndex) is InteractionTarget singleTarget &&
//            singleTarget != InteractionTarget.Null)
//        {
//            var amountSpecified = this.Plan.GetAmount(sourceIndex);
//            var amountToReserve = singleTarget.Type switch
//            {
//                TargetType.Entity => amountSpecified > 0
//                    ? amountSpecified
//                    : singleTarget.Object.StackSize,
//                _ => 1
//            };

//            if (!ReservationSystem.Reserve(
//                this.Actor,
//                this.Plan,
//                singleTarget,
//                amountToReserve))
//                return false;
//        }

//        var targets = this.Plan.GetTargetQueue(sourceIndex);
//        var amounts = this.Plan.GetAmountQueue(sourceIndex);

//        if (targets.Count != amounts.Count)
//            throw new InvalidOperationException("Target and amount queues have different lengths.");

//        for (int i = 0; i < targets.Count; i++)
//        {
//            if (!ReservationSystem.Reserve(
//                this.Actor,
//                this.Plan,
//                targets[i],
//                amounts[i]))
//                return false;
//        }

//        return true;
//    }

//    IEnumerable<Behavior> GetSteps()
//    {
//        var endMode = this.Plan.Def.Interaction.Range switch
//        {
//            InteractionRange.Touching => PathEndMode.Touching,
//            InteractionRange.Exact => PathEndMode.Exact,
//            InteractionRange.Any => PathEndMode.Any,
//            InteractionRange.InteractionSpot => PathEndMode.InteractionSpot,
//            InteractionRange.None => null,
//            _ => throw new NotImplementedException(),
//        };

//        if (endMode is not null)
//            yield return new BehaviorResolvePath(endMode).FailOnInvalidInteraction(this.Actor, this.Plan);
//        yield return new BehaviorResolveInteraction();
//    }
//    private void NextBehavior()
//    {
//        this.CurrentStepIndex++;
//    }
//    //internal bool ReserveAsManyAsPossible(InteractionTarget item, int desiredAmount)
//    //{
//    //    return this.Actor.Map.Town.ReservationManager.ReserveAsManyAsPossible(this.Actor, this.Plan, item, desiredAmount);
//    //}
//    //internal bool ReserveAsManyAsPossible(TargetIndex index, int desiredAmount)
//    //{
//    //    return this.Actor.Map.Town.ReservationManager.ReserveAsManyAsPossible(this.Actor, this.Plan, this.Plan.GetTarget(index), desiredAmount);
//    //}
//}
//public abstract class PlanExecutor : Behavior
//{
//    public abstract bool CommitReservations();
//}
