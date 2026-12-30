using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using Project1.Core.Systems.Reservations;
using Project1.Core.Towns.Designations;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Project1.Core.AI.Behaviors;

abstract public class BehaviorExecutePlan : PlanExecutor
{
    protected List<Behavior> _CachedBehaviors;
    protected int CurrentStepIndex;
    readonly List<Action> FinishActions = [];
    public bool Finished;
    bool FromJump = false;

    public BehaviorExecutePlan()
    {

    }

    protected List<Behavior> CachedBehaviors
    {
        get
        {
            if (this._CachedBehaviors is null)
            {
                this._CachedBehaviors = [];
                foreach (var bhav in this.GetSteps())
                {
                    bhav.Actor = this.Actor;
                    this._CachedBehaviors.Add(bhav);
                }
            }
            return this._CachedBehaviors;
        }
    }
    protected Behavior CurrentBehavior => this.CachedBehaviors[this.CurrentStepIndex];
    protected InteractionContext InteractionContext =>
        field ??=
            this.Plan.Def.Interaction.CreateContext(
                this.Actor,
                this.Plan.TargetA,
                this.Plan.AmountA);

    public override void CleanUp()
    {
        for (int i = 0; i < this.FinishActions.Count; i++)
            this.FinishActions[i]();
    }
    public override object Clone()
    {
        throw new NotImplementedException();
    }
    public override bool CommitReservations()
    {
        return this.ReserveExtra();
    }
    public void JumpTo(Behavior bhav)
    {
        FromJump = true;
        this.CurrentStepIndex = this.CachedBehaviors.IndexOf(bhav); //because it's increased by one 
    }
    //internal BehaviorTickResult TickNewNewInt(Actor parent, AIState state)
    //{
    //    //if (this.Plan.IsCancelled)
    //    //    return BehaviorState.Fail;
    //    //if (this.HasFailedOrEnded())
    //    //    return BehaviorState.Fail;
    //    var errors = this.Errors().ToList();
    //    if (errors.Count > 0)
    //        return new BehaviorTickResult(BehaviorState.Fail, errors, this);
    //    var current = this.CachedBehaviors[this.CurrentStepIndex];
    //    if (current is not null)
    //    {
    //        var tickResult = current.TickNewNew(parent, state);
    //        if (tickResult.State != BehaviorState.Fail && tickResult.Errors.Count > 0)
    //            throw new Exception();
    //        this.Plan.TicksCounter++;
    //        switch (tickResult.State)
    //        {
    //            case BehaviorState.Running:
    //                return tickResult;
    //            case BehaviorState.Success:
    //                this.IncrementStep();
    //                var hasNext = this.CachedBehaviors.Count > this.CurrentStepIndex;
    //                //if (hasNext) break;
    //                //return new(hasNext ? BehaviorState.Running : BehaviorState.Success, [], this);
    //                if (hasNext)
    //                    return new(BehaviorState.Running, [], this);
    //                this.Plan.MarkFinished();
    //                break;
    //            case BehaviorState.Fail:
    //                return tickResult;
    //        }
    //    }
    //    return new(BehaviorState.Success, [], this);
    //}
    public override BehaviorState Tick(Actor parent, AIState state)
    {
        var current = this.CachedBehaviors[this.CurrentStepIndex];
        if (current is not null)
        {
            var tickResult = current.TickNewNew(parent, state);
            if (tickResult.State != BehaviorState.Fail && tickResult.Errors.Count > 0)
                throw new Exception();
            this.Plan.TicksCounter++;
            if (tickResult.State == BehaviorState.Success)
            {
                this.IncrementStep();
                var hasNext = this.CachedBehaviors.Count > this.CurrentStepIndex;
                //if (hasNext) break;
                //return new(hasNext ? BehaviorState.Running : BehaviorState.Success, [], this);
                if (hasNext)
                    return BehaviorState.Running;
                this.Plan.MarkFinished();
            }
            return tickResult.State;
        }
        throw new UnreachableException();
        return BehaviorState.Success;
    }
    //public override BehaviorState Tick(Actor parent, AIState state)
    //{
    //    if (this.Plan.IsCancelled)
    //        return BehaviorState.Fail;
    //    if (this.HasFailedOrEnded())
    //        return BehaviorState.Fail;
    //    var current = this.CachedBehaviors[this.CurrentStepIndex];
    //    if (current is not null)
    //    {
    //        if (current != this.CachedBehaviors[this.CurrentStepIndex]) // if the pretick action caused a jump, return
    //            return BehaviorState.Running;
    //        this.FromJump = false;
    //        var result = current.Tick(parent, state);
    //        this.Plan.TicksCounter++;
    //        switch (result)
    //        {
    //            case BehaviorState.Running:
    //                FromJump = false;
    //                if (current.HasFailedOrEnded())   // have this here or before the switch block?
    //                    return BehaviorState.Fail;
    //                return BehaviorState.Running;
    //            case BehaviorState.Success:
    //                if (!FromJump) // workaround
    //                {
    //                    IncrementStep();
    //                    var hasNext = this.CachedBehaviors.Count > this.CurrentStepIndex;
    //                    if (!hasNext)
    //                    {
    //                        this.Plan.MarkFinished();
    //                        return BehaviorState.Success;
    //                    }
    //                }
    //                this.FromJump = false;
    //                return BehaviorState.Running;
    //            case BehaviorState.Fail:
    //                FromJump = false;
    //                return BehaviorState.Fail;
    //        }
    //    }
    //    FromJump = false;
    //    return BehaviorState.Success;
    //}
    public override (BehaviorState result, Behavior source) TickNew(Actor parent, AIState state)
    {
        var current = this.CachedBehaviors[this.CurrentStepIndex];
        var result = this.Tick(parent, state);
        return (result, current);
    }
    //internal override BehaviorTickResult TickNewNew(Actor parent, AIState state)
    //{
    //    var current = this.CachedBehaviors[this.CurrentStepIndex];
    //    var result = this.Tick(parent, state);
    //    var errors = this.Errors().ToList();
    //    if (errors.Count > 0)
    //        "asedasd".ToConsole();
    //    //result = errors.Count == 0 ? result : BehaviorState.Fail;
    //    if (result == BehaviorState.Fail && (parent.CurrentInteraction?.IsFinishing ?? false))
    //        result = BehaviorState.Running;
    //    else
    //        result = errors.Count == 0 ? result : BehaviorState.Fail;
    //    return new(result, errors, current);
    //}

    protected void AddFinishAction(Action a)
    {
        this.FinishActions.Add(a);
    }
    protected override void AddSaveData(SaveTag tag)
    {
        base.AddSaveData(tag);
        tag.Add(this.CurrentStepIndex.Save("CurrentStep"));
    }
    protected sealed override IEnumerable<string> Errors()
    {
        foreach (var error in this.ErrorsInt())
            yield return "[BEHAVIOR]: " + error;

        foreach (var condition in this.Plan.Conditions)
            foreach (var error in condition.Errors())
                yield return "[CONDITION]: " + error;

        foreach (var error in this.Plan.Def.Interaction?.Worker.Errors(this.InteractionContext) ?? [])
            yield return "[INTERACTION]: " + error;
    }
    //protected override IEnumerable<string> ErrorsInt()
    //{
    //    //foreach (var error in base.Errors())
    //    //    //yield return $"[{this.GetType().Name}]: {error}";
    //    //    yield return error;

    //    var plan = this.Plan;

    //    //foreach (var error in plan.Conditions.SelectMany(c => c.Errors()))
    //    //    yield return "[BEHAVIOR]: " + error;

    //    //if (plan.DesignationRequired &&
    //    //    !this.Actor.Map.Town.DesignationManager.IsDesignation(
    //    //        plan.TargetA, plan.Designation))
    //    //{
    //    //    yield return $"{plan.TargetA} is not a {plan.Designation} designation";
    //    //}

    //    foreach (var error in plan.Def.Interaction?.Worker.Errors(this.InteractionContext) ?? [])
    //        yield return "[INTERACTION]: " + error;
    //}
    protected Behavior FailOnNoConstructionDesignation() => this.FailOn(() =>
        !this.Actor.Map.Town.ConstructionsManager.IsDesignatedConstruction(this.Plan.TargetA.Global));
    /// <summary>
    /// Attaches a fail condition to the behavior that checks interaction feasibility while the actor is moving toward the target.
    /// Once the interaction is instantiated, the interaction itself performs the authoritative validity checks.
    /// This ensures mid-transit failures are caught early without duplicating the interaction logic.
    /// </summary>
    protected Behavior FailOnNoDesignation(DesignationDef def) => this.FailOn(() => !this.Actor.Town.DesignationManager.IsDesignation(this.Plan.TargetA, def));
    protected Behavior FailOnNoDesignation() => this.FailOn(() => !this.Actor.Map.Town.DesignationManager.IsDesignation(this.Plan.TargetA, this.Plan.Designation));
    protected abstract IEnumerable<Behavior> GetSteps();
    protected void IncrementStep()
    {
        this.CurrentStepIndex++;
    }
    protected virtual bool ReserveExtra()
    {
        return true;
    }
    protected override BehaviorState? ResolveBeforeErrors(
    Actor actor,
    AIState state)
    {
        var interaction = actor.CurrentInteraction;

        if (interaction?.Result is not bool result)
            return null;

        if (interaction.State != Interaction.States.Finished)
            return BehaviorState.Running;

        if (!result)
            return BehaviorState.Fail;

        this.Plan.MarkFinished();
        return BehaviorState.Success;
    }

    internal override void Load(SaveTag tag)
    {
        base.Load(tag);
        var currentStep = tag.GetValue<int>("CurrentStep");
        this.CurrentStepIndex = currentStep;
    }
    internal override void MapLoaded(Actor parent)
    {
        this.Actor = parent;
        this.Plan.MapLoaded(parent);
    }
    internal override void ObjectLoaded(GameObject parent)
    {
        this.Actor = parent as Actor;
        this.CurrentBehavior.ObjectLoaded(parent);
    }
    internal bool Reserve(TargetIndex index)
    {
        var amount = this.Plan.GetAmount(index);
        return this.Reserve(
            this.Plan.GetTarget(index),
            amount > 0 ? amount : -1);
    }
    internal bool Reserve(TargetIndex index, int amount)
    {
        return ReservationSystem.Reserve(
            this.Actor,
            this.Plan,
            this.Plan.GetTarget(index),
            amount);
    }
    internal bool Reserve(InteractionTarget target, int amount = -1)
    {
        return ReservationSystem.Reserve(
            this.Actor,
            this.Plan,
            target,
            amount);
    }
    internal bool Reserve(IntVec3 global)
    {
        return this.Reserve(
            new InteractionTarget(this.Actor.Map, global),
            1);
    }
    internal bool ReserveAll()
    {
        return
            this.ReserveAll(TargetIndex.A) &&
            this.ReserveAll(TargetIndex.B) &&
            this.ReserveAll(TargetIndex.C);
    }
    internal bool ReserveAll(TargetIndex sourceIndex)
    {
        if (this.Plan.GetTarget(sourceIndex) is InteractionTarget singleTarget &&
            singleTarget != InteractionTarget.Null)
        {
            var amount = this.Plan.GetAmount(sourceIndex);

            if (!this.Reserve(singleTarget, amount > 0 ? amount : -1))
                return false;
        }

        var targets = this.Plan.GetTargetQueue(sourceIndex);
        var amounts = this.Plan.GetAmountQueue(sourceIndex);

        if (targets.Count != amounts.Count)
            throw new InvalidOperationException(
                "Target and amount queues have different lengths.");

        for (int i = 0; i < targets.Count; i++)
        {
            if (!this.Reserve(targets[i], amounts[i]))
                return false;
        }

        return true;
    }
    internal override BehaviorTickResult TickWithValidation(
    Actor actor,
    AIState state)
    {
        var result = this.Tick(actor, state);

        if (result != BehaviorState.Running)
            return new(result, [], this);

        var errors = this.Errors().ToList();

        return new(
            errors.Count == 0 ? result : BehaviorState.Fail,
            errors,
            this);
    }
}


//using Project1.Core.AI.Behaviors.NodeTypes;
//using Project1.Core.Entities;
//using Project1.Core.Entities.Actors;
//using Project1.Core.Systems.Reservations;
//using Project1.Core.Towns.Designations;
//using Project1.Framework;
//using Project1.Framework.Serialization;
//using System;
//using System.Collections.Generic;

//namespace Project1.Core.AI.Behaviors;

//abstract public class BehaviorExecutePlan : PlanExecutor
//{
//    //public Plan Plan; //putting this to the base behavior class temporarily to migrate to a new plan executor behavior
//    List<Behavior> _CachedBehaviors;
//    int CurrentStepIndex;
//    readonly List<Action> FinishActions = [];
//    public bool Finished;
//    bool FromJump = false;

//    public BehaviorExecutePlan()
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

//    public override void CleanUp()
//    {
//        for (int i = 0; i < this.FinishActions.Count; i++)
//            this.FinishActions[i]();
//    }
//    public override object Clone()
//    {
//        throw new NotImplementedException();
//    }
//    public override bool CommitReservations()
//    {
//        return this.ReserveExtra();
//    }
//    public void JumpTo(Behavior bhav)
//    {
//        FromJump = true;
//        this.CurrentStepIndex = this.CachedBehaviors.IndexOf(bhav); //because it's increased by one 
//    }
//    public sealed override BehaviorState Tick(Actor parent, AIState state)
//    {
//        if (this.Plan.IsCancelled)
//            return BehaviorState.Fail;
//        if (this.HasFailedOrEnded())
//            return BehaviorState.Fail;
//        var current = this.CachedBehaviors[this.CurrentStepIndex];
//        if (current is not null)
//        {
//            current.PreTick();
//            if (current != this.CachedBehaviors[this.CurrentStepIndex]) // if the pretick action caused a jump, return
//                return BehaviorState.Running;
//            this.FromJump = false;

//            var result = current.Tick(parent, state);
//            this.Plan.TicksCounter++;

//            switch (result)
//            {
//                case BehaviorState.Running:
//                    FromJump = false;
//                    if (current.HasFailedOrEnded())   // have this here or before the switch block?
//                        return BehaviorState.Fail;
//                    return BehaviorState.Running;

//                case BehaviorState.Success:
//                    if (!FromJump) // workaround
//                    {
//                        NextBehavior();
//                        var hasNext = this.CachedBehaviors.Count > this.CurrentStepIndex;

//                        if (!hasNext)
//                            return BehaviorState.Success;
//                    }

//                    this.CachedBehaviors[this.CurrentStepIndex].PreInitAction();
//                    this.FromJump = false;
//                    return BehaviorState.Running;

//                case BehaviorState.Fail:
//                    FromJump = false;
//                    return BehaviorState.Fail;
//            }
//        }
//        FromJump = false;
//        return BehaviorState.Success;
//    }
//    public override (BehaviorState result, Behavior source) TickNew(Actor parent, AIState state)
//    {
//        var current = this.CachedBehaviors[this.CurrentStepIndex];
//        var result = this.Tick(parent, state);
//        return (result, current);
//    }

//    protected void AddFinishAction(Action a)
//    {
//        this.FinishActions.Add(a);
//    }
//    protected override void AddSaveData(SaveTag tag)
//    {
//        base.AddSaveData(tag);
//        tag.Add(this.CurrentStepIndex.Save("CurrentStep"));
//    }
//    protected Behavior FailOnNoConstructionDesignation() => this.FailOn(() => !this.Actor.Map.Town.ConstructionsManager.IsDesignatedConstruction(this.Plan.TargetA.Global));
//    /// <summary>
//    /// Attaches a fail condition to the behavior that checks interaction feasibility while the actor is moving toward the target.
//    /// Once the interaction is instantiated, the interaction itself performs the authoritative validity checks.
//    /// This ensures mid-transit failures are caught early without duplicating the interaction logic.
//    /// </summary>
//    protected Behavior FailOnNoDesignation(DesignationDef def) => this.FailOn(() => !this.Actor.Town.DesignationManager.IsDesignation(this.Plan.TargetA, def));
//    protected Behavior FailOnNoDesignation() => this.FailOn(() => !this.Actor.Map.Town.DesignationManager.IsDesignation(this.Plan.TargetA, this.Plan.Designation));
//    protected abstract IEnumerable<Behavior> GetSteps();
//    protected virtual bool ReserveExtra()
//    {
//        return true;
//    }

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
//        return this.Actor.Map.Town.ReservationManager.Reserve(this.Actor, this.Plan, this.Plan.GetTarget(index), this.Plan.GetAmount(index));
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
