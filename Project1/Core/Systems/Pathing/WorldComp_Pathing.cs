using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Project1.Core.Systems.Pathing;

public sealed class WorldComp_Pathing(WorldBase world) : WorldComp(world)
{
    const int MaxWorkPerTick = 1000;
    //const int WorkPerRequest = 10;
    const int WorkPerRequest = 1;
    const double PathingBudgetMs = 2.0;
    private readonly Queue<InternalRequest> Pending = new();
    long maxAdvanceTicks;
    long maxRegisterTicks;
    int advanceCount;
    public override void Tick()
    {
        long tickStart = Stopwatch.GetTimestamp();
        long start = Stopwatch.GetTimestamp();
        long budget = (long)(PathingBudgetMs * Stopwatch.Frequency / 1000.0);
        //while (remaining > 0 && this.Pending.Count > 0)
        while (Stopwatch.GetTimestamp() - start < budget && this.Pending.Count > 0)
        {
            var request = this.Pending.Dequeue();

            if (request.Token.IsDisposed)
                continue;

            //int work = Math.Min(WorkPerRequest, remaining);
            int work = WorkPerRequest;
            bool working = true;

            for (int i = 0; i < work && working; i++)
            {
                //remaining--;
                long startt = Stopwatch.GetTimestamp();
                working = request.Advance();
                long elapsed = Stopwatch.GetTimestamp() - startt;

                double elapsedMs = elapsed * 1000.0 / Stopwatch.Frequency;

                if (advanceCount < 30)
                {
                    $"Advance #{++advanceCount} ({request.Actor}): {elapsedMs:F3} ms".ToConsole();
                }
            }

            if (working)
            {
                this.Pending.Enqueue(request);
            }
            else if (request.Token.Path is Path path)
            {
                this.RegisterPath(request.Actor, path);
            }
        }
        double elapsedTickMs = (Stopwatch.GetTimestamp() - tickStart) * 1000.0 / Stopwatch.Frequency;

        if (elapsedTickMs > 5.0)
            $"WorldComp_Pathing.Tick took {elapsedTickMs:F3} ms".ToConsole();
    }
    private readonly Dictionary<IntVec3, HashSet<Actor>> ActorsByPathCell = new();

    private void RegisterPath(Actor actor, Path path)
    {
        long start = Stopwatch.GetTimestamp();
        foreach (var cell in path.CellsToTraverse)
        {
            if (!this.ActorsByPathCell.TryGetValue(cell, out var actors))
            {
                actors = [];
                this.ActorsByPathCell.Add(cell, actors);
            }

            actors.Add(actor);
        }
        long elapsed = Stopwatch.GetTimestamp() - start;

        if (elapsed > this.maxRegisterTicks)
            this.maxRegisterTicks = elapsed;
        double advanceMs = this.maxAdvanceTicks * 1000.0 / Stopwatch.Frequency;
        double registerMs = this.maxRegisterTicks * 1000.0 / Stopwatch.Frequency;
        $"time spent in {nameof(RegisterPath)} = {registerMs} ms".ToConsole();
        $"time spent in {nameof(InternalRequest.Advance)} = {advanceMs} ms".ToConsole();
       
    }
    internal void UnregisterPath(Actor actor, Path path)
    {
        var cells = new List<IntVec3>(path.CellsToTraverse);

        foreach (var cell in cells)
        {
            path.CellTraversed(cell);

            if (!this.ActorsByPathCell.TryGetValue(cell, out var actors))
                continue;

            actors.Remove(actor);

            if (actors.Count == 0)
                this.ActorsByPathCell.Remove(cell);
        }
    }
    internal void InvalidatePaths(IEnumerable<IntVec3> cells)
    {
        HashSet<Actor> affected = [];

        foreach (var cell in cells)
        {
            if (!this.ActorsByPathCell.TryGetValue(cell, out var actors))
                continue;

            foreach (var actor in actors)
                affected.Add(actor);
        }

        foreach (var actor in affected)
            actor.AI.State.PathingToken = null;
    }
    
    internal void RemovePathCell(Actor actor, IntVec3 cell)
    {
        var path = actor.AI.State.Path;

        if (path is null || !path.CellTraversed(cell))
            return;

        if (!this.ActorsByPathCell.TryGetValue(cell, out var actors))
            return;

        actors.Remove(actor);

        if (actors.Count == 0)
            this.ActorsByPathCell.Remove(cell);
    }
    internal PathingToken Schedule(
    Actor actor,
    IntVec3 start,
    IntVec3 finish,
    //float range,
    PathEndMode finishMode)
    {
        long startt = Stopwatch.GetTimestamp();
        var request = new InternalRequest(actor,
                                          start,
                                          finish,
                                          finishMode,
                                          path => this.UnregisterPath(actor, path));

        this.advanceCount = 0;
        this.Pending.Enqueue(request);

        double elapsedMs = (Stopwatch.GetTimestamp() - startt) * 1000.0 / Stopwatch.Frequency;

        if (elapsedMs > 1.0)
            $"Schedule took {elapsedMs:F3} ms".ToConsole();

        return request.Token;
    }

    private sealed class InternalRequest
    {
        public Actor Actor { get; }
        public PathEndMode FinishMode { get; }
        public PathingSync PathFinder { get; }
        public PathingToken Token { get; }
        //Action<Path?> OnTokenDisposed;
        public InternalRequest(
            Actor actor,
            IntVec3 start,
            IntVec3 finish,
            //float range,
            PathEndMode finishMode,
            Action<Path?> callback)
        {
            this.Actor = actor;
            this.FinishMode = finishMode;

            this.PathFinder = new PathingSync();
            this.PathFinder.Begin(actor, start, finish);

            this.Token = new PathingToken(callback);
        }

        public bool Advance()
        {
            bool working = this.PathFinder.WorkModeStepFaster(this.FinishMode);

            if (!working)
            {
                var result = this.PathFinder.GetPath();

                this.Token.Path = result;
                this.Token.IsReady = true;
            }

            return working;
        }
    }
}
