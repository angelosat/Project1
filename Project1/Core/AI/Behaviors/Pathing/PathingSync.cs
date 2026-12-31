using Project1.Core.Blocks;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.AI.Behaviors.Pathing;

public sealed class PathingSync
{
    public enum States { Stopped, Working, Finished }

    public States State;

    const float CostStraight = 10, CostDiag = 14;

    readonly MyPriorityQueue<float, PathNode> Open = new();
    readonly List<PathNode> Closed = new();
    readonly HashSet<IntVec3> Handled = new();

    IntVec3 Goal;
    readonly Dictionary<IntVec3, PathNode> CachedNodes = new();
    //public float Range;

    public IntVec3 Start, Finish, FinishPrecise;
    public InteractionTarget FinishTarget;
    Path PathInProgress;
    MapBase Map;
    Actor Actor;
    //static void ConformPathToTerrain(MapBase map, Path path)
    //{
    //    return;
    //}

    /// <summary>
    /// Returns the found path and sets the state to stopped
    /// </summary>
    /// <returns></returns>
    public Path? GetPath()
    {
        if (this.State != States.Finished)
            throw new Exception();
        this.State = Pathing.PathingSync.States.Stopped;
        if (this.PathInProgress != null)
        {
            //ConformPathToTerrain(this.Map, this.PathInProgress);
            this.PathInProgress.ConformToBlockHeights(this.Map);
        }
        return this.PathInProgress;
    }

    public void Begin(Actor actor, IntVec3 start, IntVec3 finish)//, float range = 0)
    {
        var map = actor.Map;
        if (!map.Contains(start) || !map.Contains(finish))
            throw new Exception();
        //this.Range = range;
        this.Start = start;//.ToRounded();
        this.Actor = actor;

        this.FinishTarget = new InteractionTarget(map, finish);
        this.FinishPrecise = finish;
        this.Finish = finish;//.ToRounded();

        this.Goal = this.Finish;
        this.Map = map;

        this.State = States.Working;
        this.PathInProgress = new Path();
        var startNode = new PathNode(this.Map, this.Start, this.Finish) { RegionNodeGlobal = map.GetNodeAt(this.Start.Below) };
        var finishNode = new PathNode(this.Map, this.Finish, this.Finish) { RegionNodeGlobal = map.GetNodeAt(this.Goal.Below) };
        this.CachedNodes.Clear();
        this.Open.Clear();
        this.Closed.Clear();
        this.Handled.Clear();
        this.CachedNodes.Add(this.Start, startNode);
        this.CachedNodes[this.Finish] = finishNode;
        this.Open.Enqueue(startNode.CostToGoal, startNode);
    }

    private void Fail()
    {
        this.State = Pathing.PathingSync.States.Finished;
        this.PathInProgress = null;
    }
    //public void WorkMode(PathEndMode mode)
    //{
    //    for (int i = 0; i < 100 && this.WorkModeStepFaster(mode); i++)
    //    {
    //    }
    //}

    public bool WorkModeStepFaster(PathEndMode mode)
    {
        if (this.State != Pathing.PathingSync.States.Working)
            throw new Exception(); //why is pathfinder called if it's not working?
        if (this.Open.Count > 0)
        {
            var current = this.Open.Dequeue();
            current.IsQueued = false;
            if (mode.IsFinish(this.Actor, this.Goal, current.Global) && this.Map.IsStandableIn(current.Global))
            {
                var goalnode = new PathNode(this.Map, current.Global, this.Finish) { Parent = current.Parent ?? current, CellsToTraverse = current.CellsToTraverse }; // assinging the current node's parent seems to work more correctly, but if the parent is null?
                this.PathInProgress.Build(goalnode, this.Start);
                this.State = States.Finished;
                return false;
            }
            this.Handled.Add(current.Global);
            var currentNode = current.RegionNodeGlobal;
            if (currentNode is null)
            {
                Log.Warning($"{this.Actor} tried to path from {current.Global} but the {nameof(current.RegionNodeGlobal)} is null");
                this.Fail();
                return false;
            }
            if (currentNode.North != null)
                ProcessNeighbor(current, currentNode.North);

            if (currentNode.West != null)
                ProcessNeighbor(current, currentNode.West);

            if (currentNode.East != null)
                ProcessNeighbor(current, currentNode.East);

            if (currentNode.South != null)
                ProcessNeighbor(current, currentNode.South);
            //var neighbors = currentNode.GetLinksLazy();
            //foreach (var n in neighbors) // put visibility check here
            //{
            //    var nabove = n.Global.Above;
            //    if (this.Handled.Contains(nabove))
            //        continue;
            //    if (!this.CachedNodes.TryGetValue(nabove, out var nnode))
            //    {
            //        nnode = new PathNode(this.Map, nabove, this.Finish) { RegionNodeGlobal = n };
            //        this.CachedNodes[n.Global.Above] = nnode;

            //    }

            //    if (!nnode.IsQueued)
            //    {
            //        nnode.CostFromStart = float.MaxValue;
            //        nnode.Parent = null;
            //    }
            //    UpdateNoPathableCheck(this.Map, current, nnode);
            //}
        }

        else
        {
            // no path found
            Fail();
            return false;
        }
        return true;
    }
    readonly List<IntVec2> _CostLine = [];
    static float Heuristic(IntVec3 start, IntVec3 finish)
    {
        var dx = (float)Math.Abs(finish.X - start.X);
        var dy = (float)Math.Abs(finish.Y - start.Y);
        //var dz = (float)Math.Abs(finish.Z - start.Z);
        var dmin = Math.Min(dx, dy);
        var dmax = dx + dy - dmin;
        //return dx * CostStraight + dy * CostDiag + dz * 100;
        return (dmax - dmin) * CostStraight + dmin * CostDiag;// +dz * 100; // TODO: find correct cost for climbing
    }

    void UpdateNoPathableCheck(MapBase map, PathNode current, PathNode next)
    {
        var costOld = next.CostFromStart;
        ComputeCostTheta(current, next);

        if (next.CostFromStart < costOld)
        {
            if (next.IsQueued)
                this.Open.Remove(next);

            this.Open.Enqueue(next.CostFromStart + Heuristic(next.Global, this.Goal), next);
            next.IsQueued = true;
        }
    }

    const float BlockBaseCost = 100; //TODO: find best cost for making ai prefer pathways

    void ComputeCostTheta(PathNodeBase current, PathNodeBase next)
    {
        //var passedcells = new List<IntVec3>();
        //var los = current.Parent != null && LineOfSight(current.Map, current.Parent.Global, next.Global, out passedcells);
        List<IntVec3> passedcells;
        bool los;

        if (current.Parent != null)
            los = LineOfSight(current.Map, current.Parent.Global, next.Global, out passedcells);
        else
        {
            los = false;
            passedcells = null!;
        }
        float cost, costCheck;
        if (los)
        {
            cost = GetCostTheta(current.Parent, next);

            costCheck = current.Parent.CostFromStart + cost;
            if (costCheck < next.CostFromStart)
            {
                next.Parent = current.Parent;
                next.CostFromStart = costCheck;
                next.CellsToTraverse = passedcells;
            }
        }
        else
        {
            cost = GetCostThetaSingle(current, next);

            costCheck = current.CostFromStart + cost;
            if (costCheck < next.CostFromStart)
            {
                next.Parent = current;
                next.CostFromStart = costCheck;
                next.CellsToTraverse = [];// passedcells;
            }
        }
    }
    float GetCostTheta(PathNodeBase current, PathNodeBase next)
    {
        // get an 1-wide line between the two positions and sum the block pathing costs below the line
        if (current.Global.Z != next.Global.Z)
            throw new NotImplementedException();

        var z = next.Global.Z;
        var x1 = current.Global.X;
        var y1 = current.Global.Y;
        var x2 = next.Global.X;
        var y2 = next.Global.Y;

        //var positions = LineHelper.Plot2D(x1, y1, x2, y2);
        //for (int i = 1; i < positions.Count; i++)
        //{
        //    var pos = new IntVec3(positions[i].X, positions[i].Y, z);
        //    cost += GetCostThetaSingle(a, pos);
        //    a = pos;
        //}

        LineHelper.Plot2D(x1, y1, x2, y2, this._CostLine);
        float cost = 0;
        var a = current.Global;
        for (int i = 1; i < this._CostLine.Count; i++)
        {
            var pos = new IntVec3(this._CostLine[i].X, this._CostLine[i].Y, z);
            cost += GetCostThetaSingle(a, pos);
            a = pos;
        }
        return cost;



        //// get an 1-wide line between the two positions and sum the block pathing costs below the line
        //if (current.Global.Z != next.Global.Z)
        //    throw new NotImplementedException();
        //var z = next.Global.Z;
        //var x1 = (int)(current.Global.X);
        //var y1 = (int)(current.Global.Y);
        //var x2 = (int)(next.Global.X);
        //var y2 = (int)(next.Global.Y);

        //var positions = LineHelper.Plot2D(x1, y1, x2, y2);
        //positions.RemoveAt(0);
        //var positionsVec3 = positions.Select(p => new IntVec3(p.X, p.Y, z));
        //float cost = 0;
        //var a = current.Global;
        //foreach (var pos in positionsVec3)
        //{
        //    cost += GetCostThetaSingle(a, pos);
        //    a = pos;
        //}
        //return cost;
    }
    float GetCostThetaSingle(PathNodeBase current, PathNodeBase next)
    {
        return this.GetCostThetaSingle(current.Global, next.Global);
    }
    float GetCostThetaSingle(IntVec3 current, IntVec3 next)
    {
        var blockCost = Block.GetPathingCost(this.Map, next - IntVec3.UnitZ);
        var stepcost = GetStepCost(current, next);
        var cost = stepcost + blockCost * BlockBaseCost;
        return cost;
    }
    float GetStepCost(IntVec3 a, IntVec3 b)
    {
        var cost = (a.X == b.X || a.Y == b.Y) ? CostStraight : CostDiag;
        if (b.Z - a.Z == 1)
        {
            var blockheight = Block.GetBlockHeight(this.Map, b.Below);
            if (blockheight > .5f)
                cost += CostStraight * 6f;// 4.5f;// *= 20; 
        }
        // the cost of going around a block should be less than the cost of jumping on it. 
        // the cost of going around a block is coststraight * number of blocks the ai should prefer of walking instead of jumping. 
        // for example entering the area around a block and exiting at the opposite side would be coststraight * 4. 
        // if the ai would go completely around it would be coststraight * 6
        // for now we'll let it prefer jumping if it has to walk more than a semicircle around the block so the cost should be coststraight * 4.5 (???)
        return cost;
    }
    static public bool IsNotPathable(MapBase map, IntVec3 global)
        => !IsPathable(map, global);
    static public bool IsPathable(MapBase map, IntVec3 global)
    {
        // WARNING! can't check directly below in case the destination is a halbblock with air underneath.
        // so adjust the vector to above().floor() or below().ceiling() or just ceiling() ??
        //global = global.CeilingZ();

        if (!map.TryGetAllInt(global.X, global.Y, global.Z - 1, out var chunk, out int below))
            return false;

        var blockBelow = chunk.GetBlockDef(below);
        if (!blockBelow.Block.IsSolid(chunk.GetBlockData(below)))
            return false;

        //var cell = Chunk.GetCellIndexInt(global);
        var cell = below + Chunk.CellIndexVerticalOffsetUnit;
        var block = chunk.GetBlockDef(cell);
        // TODO: check both at the same time          
        if (!block.Block.IsPathable(chunk.GetBlockData(cell)))
            return false;
        return true;

        //if (!map.IsSolid(global.Below))
        //    return false;

        //// TODO: check both at the same time          
        //if (!map.IsPathable(global))
        //    return false;

        //return true;
    }
    void ProcessNeighbor(PathNode current, RegionNode n)
    {
        var nabove = n.Global.Above;

        if (this.Handled.Contains(nabove))
            return;

        if (!this.CachedNodes.TryGetValue(nabove, out var nnode))
        {
            nnode = new PathNode(this.Map, nabove, this.Finish)
            {
                RegionNodeGlobal = n
            };

            this.CachedNodes[nabove] = nnode;
        }

        if (!nnode.IsQueued)
        {
            nnode.CostFromStart = float.MaxValue;
            nnode.Parent = null;
        }

        UpdateNoPathableCheck(this.Map, current, nnode);
    }
    static public bool LineOfSight(MapBase map, IntVec3 a, IntVec3 b, out List<IntVec3> cells)
    {
        if (a.Z == b.Z)
            //return LineHelper.LineOfSight(a.X, a.Y, a.Z, b.X, b.Y, b.Z, p => LosPathableFailCondition(map, p), out cells);
            //return LineHelper.LineOfSight(a.X, a.Y, a.Z, b.X, b.Y, b.Z, p => !IsPathable(map, p), out cells);
            return MapHelper.LineOfSight(map, a.X, a.Y, a.Z, b.X, b.Y, b.Z, IsNotPathable, out cells);
        cells = [];// new List<Vector3>();
        return false;
    }
    //public static bool LosPathableFailCondition(MapBase map, IntVec3 p)
    //{
    //    var below = p - IntVec3.UnitZ;
    //    var solidbelow = map.IsSolid(below);
    //    if (!solidbelow)
    //        return true;

    //    var unpathablecurrent = !map.IsPathable(p);
    //    return unpathablecurrent; // i'm testing returning here to make the ai prefer going around single height blocks instead of jumping over them 
    //}
}


//using Project1.Core.Blocks;
//using Project1.Core.Entities.Actors;
//using Project1.Core.Simulation;
//using Project1.Framework;
//using Project1.Framework.Helpers;
//using System;
//using System.Collections.Generic;
//using System.Linq;

//namespace Project1.Core.AI.Behaviors.Pathing;

//public sealed class PathingSync
//{
//    public enum States { Stopped, Working, Finished }

//    public States State;

//    const float CostStraight = 10, CostDiag = 14;

//    readonly MyPriorityQueue<float, PathNode> Open = new();
//    readonly List<PathNode> Closed = new();
//    readonly HashSet<IntVec3> Handled = new();

//    IntVec3 Goal;
//    readonly Dictionary<IntVec3, PathNode> CachedNodes = new();
//    //public float Range;

//    public IntVec3 Start, Finish, FinishPrecise;
//    public InteractionTarget FinishTarget;
//    Path PathInProgress;
//    MapBase Map;
//    Actor Actor;
//    //static void ConformPathToTerrain(MapBase map, Path path)
//    //{
//    //    return;
//    //}

//    /// <summary>
//    /// Returns the found path and sets the state to stopped
//    /// </summary>
//    /// <returns></returns>
//    public Path? GetPath()
//    {
//        if (this.State != States.Finished)
//            throw new Exception();
//        this.State = Pathing.PathingSync.States.Stopped;
//        if (this.PathInProgress != null)
//        {
//            //ConformPathToTerrain(this.Map, this.PathInProgress);
//            this.PathInProgress.ConformToBlockHeights(this.Map);
//        }
//        return this.PathInProgress;
//    }

//    public void Begin(Actor actor, IntVec3 start, IntVec3 finish)//, float range = 0)
//    {
//        var map = actor.Map;
//        if (!map.Contains(start) || !map.Contains(finish))
//            throw new Exception();
//        //this.Range = range;
//        this.Start = start;//.ToRounded();
//        this.Actor = actor;

//        this.FinishTarget = new InteractionTarget(map, finish);
//        this.FinishPrecise = finish;
//        this.Finish = finish;//.ToRounded();

//        this.Goal = this.Finish;
//        this.Map = map;

//        this.State = States.Working;
//        this.PathInProgress = new Path();
//        var startNode = new PathNode(this.Map, this.Start, this.Finish) { RegionNodeGlobal = map.GetNodeAt(this.Start.Below) };
//        var finishNode = new PathNode(this.Map, this.Finish, this.Finish) { RegionNodeGlobal = map.GetNodeAt(this.Goal.Below) };
//        this.CachedNodes.Clear();
//        this.Open.Clear();
//        this.Closed.Clear();
//        this.Handled.Clear();
//        this.CachedNodes.Add(this.Start, startNode);
//        this.CachedNodes[this.Finish] = finishNode;
//        this.Open.Enqueue(startNode.CostToGoal, startNode);
//    }

//    private void Fail()
//    {
//        this.State = Pathing.PathingSync.States.Finished;
//        this.PathInProgress = null;
//    }
//    //public void WorkMode(PathEndMode mode)
//    //{
//    //    for (int i = 0; i < 100 && this.WorkModeStepFaster(mode); i++)
//    //    {
//    //    }
//    //}

//    public bool WorkModeStepFaster(PathEndMode mode)
//    {
//        if (this.State != Pathing.PathingSync.States.Working)
//            throw new Exception(); //why is pathfinder called if it's not working?
//        if (this.Open.Count > 0)
//        {
//            var current = this.Open.Dequeue();
//            current.IsQueued = false;
//            if (mode.IsFinish(this.Actor, this.Goal, current.Global) && this.Map.IsStandableIn(current.Global))
//            {
//                var goalnode = new PathNode(this.Map, current.Global, this.Finish) { Parent = current.Parent ?? current, CellsToTraverse = current.CellsToTraverse }; // assinging the current node's parent seems to work more correctly, but if the parent is null?
//                this.PathInProgress.Build(goalnode, this.Start);
//                this.State = States.Finished;
//                return false;
//            }
//            this.Handled.Add(current.Global);
//            var currentNode = current.RegionNodeGlobal;
//            if (currentNode is null)
//            {
//                Log.Warning($"{this.Actor} tried to path from {current.Global} but the {nameof(current.RegionNodeGlobal)} is null");
//                this.Fail();
//                return false;
//            }
//            var neighbors = currentNode.GetLinksLazy();
//            foreach (var n in neighbors) // put visibility check here
//            {
//                var nabove = n.Global.Above;
//                if (this.Handled.Contains(nabove))
//                    continue;
//                if (!this.CachedNodes.TryGetValue(nabove, out var nnode))
//                {
//                    nnode = new PathNode(this.Map, nabove, this.Finish) { RegionNodeGlobal = n };
//                    this.CachedNodes[n.Global.Above] = nnode;

//                }

//                if (!nnode.IsQueued)
//                {
//                    nnode.CostFromStart = float.MaxValue;
//                    nnode.Parent = null;
//                }
//                UpdateNoPathableCheck(this.Map, current, nnode);
//            }
//        }

//        else
//        {
//            // no path found
//            Fail();
//            return false;
//        }
//        return true;
//    }

//    static float Heuristic(IntVec3 start, IntVec3 finish)
//    {
//        var dx = (float)Math.Abs(finish.X - start.X);
//        var dy = (float)Math.Abs(finish.Y - start.Y);
//        //var dz = (float)Math.Abs(finish.Z - start.Z);
//        var dmin = Math.Min(dx, dy);
//        var dmax = dx + dy - dmin;
//        //return dx * CostStraight + dy * CostDiag + dz * 100;
//        return (dmax - dmin) * CostStraight + dmin * CostDiag;// +dz * 100; // TODO: find correct cost for climbing
//    }

//    void UpdateNoPathableCheck(MapBase map, PathNode current, PathNode next)
//    {
//        var costOld = next.CostFromStart;
//        ComputeCostTheta(current, next);

//        if (next.CostFromStart < costOld)
//        {
//            this.Open.Remove(next);
//            this.Open.Enqueue(next.CostFromStart + Heuristic(next.Global, this.Goal), next);
//            next.IsQueued = true;
//        }
//    }

//    const float BlockBaseCost = 100; //TODO: find best cost for making ai prefer pathways

//    void ComputeCostTheta(PathNodeBase current, PathNodeBase next)
//    {
//        var passedcells = new List<IntVec3>();
//        var los = current.Parent != null && LineOfSight(current.Map, current.Parent.Global, next.Global, out passedcells);
//        float cost, costCheck;
//        if (los)
//        {
//            cost = GetCostTheta(current.Parent, next);

//            costCheck = current.Parent.CostFromStart + cost;
//            if (costCheck < next.CostFromStart)
//            {
//                next.Parent = current.Parent;
//                next.CostFromStart = costCheck;
//                next.CellsToTraverse = passedcells;
//            }
//        }
//        else
//        {
//            cost = GetCostThetaSingle(current, next);

//            costCheck = current.CostFromStart + cost;
//            if (costCheck < next.CostFromStart)
//            {
//                next.Parent = current;
//                next.CostFromStart = costCheck;
//                next.CellsToTraverse = passedcells;
//            }
//        }
//    }
//    float GetCostTheta(PathNodeBase current, PathNodeBase next)
//    {
//        // get an 1-wide line between the two positions and sum the block pathing costs below the line
//        if(current.Global.Z != next.Global.Z)
//            throw new NotImplementedException();
//        var z = next.Global.Z;
//        var x1 = (int)(current.Global.X);
//        var y1 = (int)(current.Global.Y);
//        var x2 = (int)(next.Global.X);
//        var y2 = (int)(next.Global.Y);

//        var positions = LineHelper.Plot2D(x1, y1, x2, y2);
//        positions.RemoveAt(0);
//        var positionsVec3 = positions.Select(p => new IntVec3(p.X, p.Y, z));
//        float cost = 0;
//        var a = current.Global;
//        foreach (var pos in positionsVec3)
//        {
//            cost += GetCostThetaSingle(a, pos);
//            a = pos;
//        }
//        return cost;
//    }
//    float GetCostThetaSingle(PathNodeBase current, PathNodeBase next)
//    {
//        return this.GetCostThetaSingle(current.Global, next.Global);
//    }
//    float GetCostThetaSingle(IntVec3 current, IntVec3 next)
//    {
//        var blockCost = Block.GetPathingCost(this.Map, next - IntVec3.UnitZ);
//        var stepcost = GetStepCost(current, next);
//        var cost = stepcost + blockCost * BlockBaseCost;
//        return cost;
//    }
//    float GetStepCost(IntVec3 a, IntVec3 b)
//    {
//        var cost = (a.X == b.X || a.Y == b.Y) ? CostStraight : CostDiag;
//        if (b.Z - a.Z == 1)
//        {
//            var blockheight = Block.GetBlockHeight(this.Map, b.Below);
//            if (blockheight > .5f)
//                cost += CostStraight * 6f;// 4.5f;// *= 20; 
//        }
//        // the cost of going around a block should be less than the cost of jumping on it. 
//        // the cost of going around a block is coststraight * number of blocks the ai should prefer of walking instead of jumping. 
//        // for example entering the area around a block and exiting at the opposite side would be coststraight * 4. 
//        // if the ai would go completely around it would be coststraight * 6
//        // for now we'll let it prefer jumping if it has to walk more than a semicircle around the block so the cost should be coststraight * 4.5 (???)
//        return cost;
//    }

//    static public bool IsPathable(MapBase map, IntVec3 global)
//    {
//        // WARNING! can't check directly below in case the destination is a halbblock with air underneath.
//        // so adjust the vector to above().floor() or below().ceiling() or just ceiling() ??
//        //global = global.CeilingZ();
//        if (!map.IsSolid(global.Below))
//            return false;

//        // TODO: check both at the same time          
//        if (!map.IsPathable(global))
//            return false;

//        return true;
//    }

//    static public bool LineOfSight(MapBase map, IntVec3 a, IntVec3 b, out List<IntVec3> cells)
//    {
//        if (a.Z == b.Z)
//            return LineHelper.LineOfSight(a.X, a.Y, a.Z, b.X, b.Y, b.Z, p => LosPathableFailCondition(map, p), out cells);
//        cells = [];// new List<Vector3>();
//        return false;
//    }
//    public static bool LosPathableFailCondition(MapBase map, IntVec3 p)
//    {
//        var below = p - IntVec3.UnitZ;
//        var solidbelow = map.IsSolid(below);
//        if (!solidbelow)
//            return true;

//        var unpathablecurrent = !map.IsPathable(p);
//        return unpathablecurrent; // i'm testing returning here to make the ai prefer going around single height blocks instead of jumping over them 
//    }
//}
