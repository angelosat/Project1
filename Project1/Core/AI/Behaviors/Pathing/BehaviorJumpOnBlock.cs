using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Blocks;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;
using System.Linq;

namespace Project1.Core.AI.Behaviors.Pathing;

class BehaviorJumpOnBlock : Behavior
{
    const float MaxClimbableHeight = .5f;
    const float VelocityFactorForNextStep = 4;
    public override BehaviorState Tick(Actor parent, AIState state)
    {
        if (!parent.Mobile.CanJump)
            return BehaviorState.Success;

        var v = parent.Velocity;
        if (v.Z != 0)
            return BehaviorState.Success;
        if (parent.Acceleration == 0)
            return BehaviorState.Success;

        var parentGlobal = parent.Global;
        var nextStep = parentGlobal + parent.Velocity * VelocityFactorForNextStep;
        var footprintCorners = parent.GetBoundingBox(nextStep).GetCorners().Where(c => c.Z == parentGlobal.Z);
        // TODO : check only leading corners, not all 
        foreach(var corner in footprintCorners)
        {
            //var cell = parent.Map.GetCell(corner);
            //if (cell == null)
            //    continue;
            if (!parent.Map.TryGetAllInt(corner, out var chunk, out var index))
                continue;

            //var isNextBlockSolid = cell.IsSolid();
            var isNextBlockSolid = chunk.IsSolid(index);
            var indexAbove = corner.Above().ToCell().ToCellIndex();
            //var isAboveNextBlockSolid = parent.Map.IsSolid(corner.Above());
            var isAboveNextBlockSolid = chunk.IsSolid(indexAbove);
            //float nextBlockHeight = Block.GetBlockHeight(parent.Map, corner);
            float nextBlockHeight = chunk.GetBlockHeight(index, corner.ToBlock());

            var cellZ = ((IntVec3)corner).Z;
            //var heightDifference = (cell.Z + nextBlockHeight) - parentGlobal.Z;
            var heightDifference = (cellZ + nextBlockHeight) - parentGlobal.Z;
            if (isNextBlockSolid && 
                !isAboveNextBlockSolid &&
                heightDifference > MaxClimbableHeight)
            {
                parent.Jump();
                return BehaviorState.Success;
            }
        }
        return BehaviorState.Success;
    }
    public override object Clone()
    {
        throw new NotImplementedException();
    }
}
