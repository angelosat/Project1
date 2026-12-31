using Project1.Core.Blocks;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors.Pathing;

public sealed class Path : IEnumerator<IntVec3>
{
    readonly HashSet<IntVec3> _CellsToTraverse = [];
    internal IEnumerable<IntVec3> CellsToTraverse => this._CellsToTraverse;
    int CurrentWaypointIndex;
    //public Stack<IntVec3> Stack;
    IntVec3[] Waypoints;

    public IntVec3 Current => this.Waypoints[this.CurrentWaypointIndex];
    object IEnumerator.Current => this.Current;
    public bool IsLastStep => this.CurrentWaypointIndex == this.Waypoints.Length - 1;
    public IntVec3 Previous => this.Waypoints[this.CurrentWaypointIndex - 1];

    public void ConformToBlockHeights(MapBase map)
    {
        for (int i = 0; i < this.Waypoints.Length; i++)
        {
            var step = this.Waypoints[i];
            var blockHeight = Block.GetBlockHeight(map, step - IntVec3.UnitZ);
            this.Waypoints[i] = new IntVec3(step.X, step.Y, step.Z + blockHeight - 1);
        }
    }
    public void Dispose()
    {
        //throw new NotImplementedException();
    }
    internal bool Contains(IntVec3 cell)
        => this._CellsToTraverse.Contains(cell);
    //public bool IsValid(Actor entity)
    //{
    //    var global = entity.Cell;
    //    this._CellsToTraverse.Remove(global);
    //    foreach (var cell in this.CellsToTraverse)
    //    {
    //        if (PathingSync.LosPathableFailCondition(entity.Map, cell))
    //            return false;
    //    }
    //    return true;
    //}
    public bool MoveNext()
    {
        this.CurrentWaypointIndex++;
        return this.CurrentWaypointIndex < this.Waypoints.Length;
    }
    public void Reset()
    {
        throw new NotImplementedException();
    }
    //public Path(List<IntVec3> steps)
    //{
    //    this.Stack = new Stack<IntVec3>(steps);
    //}
    //public override string ToString()
    //{
    //    var text = "";
    //    foreach (var item in this.Stack)
    //        text += item.ToString() + "\n";
    //    return text.TrimEnd('\n');
    //}

    internal void Build(PathNodeBase node, IntVec3 start)
    {
        var stack = new Stack<IntVec3>();
        var current = node;
        while (current.Parent != null)
        {
            stack.Push(current.Global);

            var curr = current.Global;
            var prev = current.Parent.Global;
            if (curr.Z == prev.Z)
            {
                var cells = current.CellsToTraverse;
                foreach (var c in cells)
                    this._CellsToTraverse.Add(c);
            }
            current = current.Parent;
        }
        this.Waypoints = stack.ToArray();
    }

    internal bool CellTraversed(IntVec3 next)
        => this._CellsToTraverse.Remove(next);
}
