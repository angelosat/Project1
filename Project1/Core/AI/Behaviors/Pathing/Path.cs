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
    readonly HashSet<IntVec3> CellsToTraverse = [];
    int CurrentStepIndex;
    //public Stack<IntVec3> Stack;
    IntVec3[] Steps;

    public IntVec3 Current => this.Steps[this.CurrentStepIndex];
    object IEnumerator.Current => this.Current;
    public bool IsLastStep => this.CurrentStepIndex == this.Steps.Length - 1;
    public IntVec3 Previous => this.Steps[this.CurrentStepIndex - 1];

    public void ConformToBlockHeights(MapBase map)
    {
        for (int i = 0; i < this.Steps.Length; i++)
        {
            var step = this.Steps[i];
            var blockHeight = Block.GetBlockHeight(map, step - IntVec3.UnitZ);
            this.Steps[i] = new IntVec3(step.X, step.Y, step.Z + blockHeight - 1);
        }
    }
    public void Dispose()
    {
        //throw new NotImplementedException();
    }
    internal bool Contains(IntVec3 cell)
        => this.CellsToTraverse.Contains(cell);
    public bool IsValid(Actor entity)
    {
        var global = entity.Cell;
        this.CellsToTraverse.Remove(global);
        foreach (var cell in this.CellsToTraverse)
        {
            if (PathingSync.LosPathableFailCondition(entity.Map, cell))
                return false;
        }
        return true;
    }
    public bool MoveNext()
    {
        this.CurrentStepIndex++;
        return this.CurrentStepIndex < this.Steps.Length;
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
                    this.CellsToTraverse.Add(c);
            }
            current = current.Parent;
        }
        this.Steps = stack.ToArray();
    }

    internal bool CellTraversed(IntVec3 next)
        => this.CellsToTraverse.Remove(next);
}
