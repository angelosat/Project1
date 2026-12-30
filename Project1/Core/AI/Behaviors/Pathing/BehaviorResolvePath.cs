using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using SharpDX.Direct2D1;
using System;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors.Pathing;

class BehaviorResolvePath : BehaviorQueue
{
    public BehaviorResolvePath(TargetIndex targetInd)
        : this((int)targetInd, PathEndMode.Touching)
    {

    }

    public BehaviorResolvePath(InteractionTarget target)
        : this(target, PathEndMode.Touching)
    {
    }
    public BehaviorResolvePath(InteractionTarget target, PathEndMode mode)
    {
        this.Children = new List<Behavior>(){
                new BehaviorInverter(new BehaviorEnsureNextCellTraversable()),
                new BehaviorResolveDoors(),
                new BehaviorInverter(new BehaviorJumpOnBlock()),
                new BehaviorInverter(new BehaviorCrouch()),
                new BehaviorInverter(new BehaviorUnstuck()),
                new BehaviorQueue(
                    new BehaviorInverter(new BehaviorFindPath(target, mode, "path")), // TODO: completely fail behavior if no path found
                    new BehaviorFollowPathNewNew()) // TODO: if path is invalidated while following, return to the find path behavior to find a new path
        };
    }
    public BehaviorResolvePath(TargetIndex targetInd, PathEndMode mode)
        :this((int)targetInd, mode)
    {

    }
    public BehaviorResolvePath(PathEndMode mode)
        : this((int)TargetIndex.A, mode)
    {

    }
    public BehaviorResolvePath(int targetInd, PathEndMode mode)
    {
        this.Children = new List<Behavior>(){
                new BehaviorInverter(new BehaviorEnsureNextCellTraversable()),
                new BehaviorResolveDoors(),
                new BehaviorInverter(new BehaviorJumpOnBlock()),
                new BehaviorInverter(new BehaviorCrouch()),
                new BehaviorInverter(new BehaviorUnstuck()),
                new BehaviorQueue(
                    new BehaviorInverter(new BehaviorFindPath(targetInd, mode, "path")),
                    new BehaviorFollowPathNewNew())
        };
    }

    public BehaviorResolvePath(InteractionRange range)
        : this(range switch
        {
            InteractionRange.Touching => PathEndMode.Touching,
            InteractionRange.Exact => PathEndMode.Exact,
            InteractionRange.Any => PathEndMode.Any,
            InteractionRange.InteractionSpot => PathEndMode.InteractionSpot,
            InteractionRange.None => null,
            _ => throw new NotImplementedException(),
        })
    {
    }

    public override BehaviorState Tick(Actor parent, AIState state)
    {
        return base.Tick(parent, state);
    }
}
