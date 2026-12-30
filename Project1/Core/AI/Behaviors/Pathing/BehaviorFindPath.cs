using System;
using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Pathing;
using Project1.Framework;

namespace Project1.Core.AI.Behaviors.Pathing;

sealed class BehaviorFindPath : Behavior
{
    readonly PathEndMode FinishMode = PathEndMode.Touching;
    readonly float Range;
    readonly int TargetInd;
    readonly string TargetName, PathName = "path";

    public BehaviorFindPath(string variableName, string pathName, float range = 0)
    {
        this.TargetName = variableName;
        this.Range = range;
        this.PathName = pathName;
    }
    public BehaviorFindPath(InteractionTarget target, PathEndMode mode, string pathname)
    {
        this.Target = target;
        this.PathName = pathname;
        this.FinishMode = mode;
    }
    public BehaviorFindPath(int targetInd, PathEndMode mode, string pathname)
    {
        this.TargetInd = targetInd;
        this.PathName = pathname;
        this.FinishMode = mode;
    }

    InteractionTarget Target { get => this.Actor.CurrentPlan.GetTarget(this.TargetInd); set { } }

    public override object Clone()
    {
        return new BehaviorFindPath(this.TargetName, this.PathName, this.Range);
    }
    public override BehaviorState Tick(Actor parent, AIState state)
    {
        //if (state.Path is not null)
        //    return BehaviorState.Success;
        if (state.Path is not null)
        {
            //parent.MoveToggle(true);
            //parent.WalkToggle(!state.CurrentPlan.Urgent);
            return BehaviorState.Success;
        }
        this.Actor = parent;

        if (state.PathingToken is null)
        {
            if (parent.Physics.MidAir)
                return BehaviorState.Running;

            state.PathingToken = PathingSystem.Schedule(
                parent,
                parent.GetCellStandingOn().Above(),
                this.Target.Global,
                this.FinishMode);

            return BehaviorState.Running;
        }

        var token = state.PathingToken;

        if (!token.IsReady)
            return BehaviorState.Running;

        if (token.Path is null)
        {
            state.PathingToken = null;
            return BehaviorState.Fail;
        }

        parent.MoveToggle(true);
        parent.WalkToggle(!state.CurrentPlan.Urgent);

        return BehaviorState.Success;
    }
}

//sealed class BehaviorFindPath : Behavior
//{
//    readonly string TargetName, PathName = "path";
//    readonly int TargetInd;
//    InteractionTarget Target { get => this.Actor.CurrentPlan.GetTarget(this.TargetInd); set { } }

//    readonly float Range;
//    readonly PathEndMode FinishMode = PathEndMode.Touching;
//    public BehaviorFindPath(string variableName, string pathName, float range = 0)
//    {
//        this.TargetName = variableName;
//        this.Range = range;
//        this.PathName = pathName;
//    }
//    public BehaviorFindPath(InteractionTarget target, PathEndMode mode, string pathname)
//    {
//        this.Target = target;
//        this.PathName = pathname;
//        this.FinishMode = mode;
//    }
//    public BehaviorFindPath(int targetInd, PathEndMode mode, string pathname)
//    {
//        this.TargetInd = targetInd;
//        this.PathName = pathname;
//        this.FinishMode = mode;
//    }
//    public override BehaviorState Tick(Actor parent, AIState state)
//    {
//        // only execute if there's no current path
//        if (state.Path is not null)
//            return BehaviorState.Success;

//        this.Actor = parent;

//        switch (state.PathFinder.State)
//        {
//            case PathingSync.States.Stopped:
//                if (!this.Actor.Physics.MidAir) // DONT START PATHING if actor is mid air, because then the starting node will be null
//                {
//                    state.PathFinder.Begin(parent, parent.GetCellStandingOn().Above(), this.Target.Global, this.Range);
//                    state.PathFinder.WorkMode(this.FinishMode);
//                }
//                return BehaviorState.Running;

//            case PathingSync.States.Working:
//                state.PathFinder.WorkMode(this.FinishMode);
//                return BehaviorState.Running;

//            case PathingSync.States.Finished:
//                var path = state.PathFinder.GetPath();
//                state.Blackboard[this.PathName] = path;
//                state.Path = path;
//                if (path is not null)
//                {
//                    parent.MoveToggle(true);
//                    parent.WalkToggle(!state.CurrentPlan.Urgent);
//                    return BehaviorState.Success;
//                }
//                else
//                {
//                    //(parent.Net as Server)?.SyncReport($"{parent.Name} failed to find path from {parent.GetCellStandingOn().Above()} to {this.Target.Global}! {state.PathFinder.Ticks}");
//                    return BehaviorState.Fail;
//                }

//            default:
//                break;
//        }
//        throw new Exception();
//    }

//    public override object Clone()
//    {
//        return new BehaviorFindPath(this.TargetName, this.PathName, this.Range);
//    }
//}
