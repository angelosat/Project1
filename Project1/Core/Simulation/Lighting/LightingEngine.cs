using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Project1.Core.Simulation.Lighting;

public sealed class LightingEngine(MapBase map)
{
    readonly Dictionary<IntVec3, PositionQuery> Cache = [];

    readonly Queue<PositionQuery> DarkenQueue = new();

    readonly HashSet<IntVec3> DarkenQueued = [];

    readonly MapBase Map = map;

    readonly Queue<PositionQuery> Queue = [];

    readonly HashSet<IntVec3> Queued = [];

    void DarkenBlockImmediateWorking(PositionQuery origin)
    {
        this.DarkenQueue.Clear();
        this.DarkenQueued.Clear();
        this.DarkenQueue.Enqueue(origin);
        this.DarkenQueued.Add(origin.Global);
        while (DarkenQueue.Count > 0)
        {
            var pos = this.DarkenQueue.Dequeue();
            this.DarkenQueued.Remove(pos.Global);
            if (pos.Cell.Opaque)
                continue;

            pos.Chunk.SetBlockLight(pos, pos.Cell.Luminance);

            foreach (var n in pos.Global.GetAdjacentLazy())
            {
                if (!this.TryQueryPosition(n, out var npos))
                    continue;
                var nlight = npos.Chunk.GetBlockLight(npos.CellIndex);

                if (nlight > 0 && !npos.Cell.Opaque)
                {
                    if (!this.DarkenQueued.Contains(npos.Global))
                    {
                        this.DarkenQueue.Enqueue(npos);
                        this.DarkenQueued.Add(npos.Global);
                    }
                    else
                    {
                        if (!this.Queued.Contains(npos.Global))
                        {
                            this.Queue.Enqueue(npos);
                            this.Queued.Add(npos.Global);
                        }
                    }
                }
            }
        }
    }
    void DarkenImmediateWorking(PositionQuery origin)
    {
        this.DarkenQueue.Clear();
        this.DarkenQueued.Clear();
        this.DarkenQueue.Enqueue(origin);
        this.DarkenQueued.Add(origin.Global);
        while (this.DarkenQueue.Count > 0)
        {
            var pos = this.DarkenQueue.Dequeue();
            byte nlight;
            if (pos.Chunk.IsAboveHeightMap(pos.Local))
                continue;
            pos.Chunk.SetSkylight(pos, 0);

            var neighbors = pos.Global.GetAdjacentLazy();
            foreach (var n in neighbors)
            {
                if (!this.TryQueryPosition(n, out var nquery))
                    continue;
                if (nquery.Chunk.IsAboveHeightMap(n))
                {
                    // force requeue block for brightening even if it was already queued?
                    //if (!this.Queued.Contains(pos.Global))
                    //{
                    this.Queue.Enqueue(pos);
                    //this.Queued.Add(pos.GlobalCellId);
                    this.Queued.Add(pos.Global);
                    //}
                    continue;
                }
                nlight = nquery.Chunk.GetSkylight(nquery.CellIndex);

                if (!nquery.Cell.Opaque)
                    //if (!this.DarkenQueued.Contains(nquery.GlobalCellId))
                    if (!this.DarkenQueued.Contains(nquery.Global))
                    {
                        this.DarkenQueue.Enqueue(nquery);
                        //this.DarkenQueued.Add(nquery.GlobalCellId);
                        this.DarkenQueued.Add(nquery.Global);
                    }
            }
        }
    }
    byte GetNextBlockLightImmediate(PositionQuery pos)
    {
        byte maxAdjLight = 0;

        foreach (var n in pos.Global.GetAdjacentLazy())
        {
            if (!this.TryQueryPosition(n, out var nquery))
                continue;
            if (nquery.Cell.Opaque)
                continue;
            byte l = nquery.Chunk.GetBlockLight(nquery.CellIndex);
            maxAdjLight = Math.Max(maxAdjLight, l);
        }

        if (pos.Cell.Opaque)
            return 0;
        if (pos.Cell.Luminance > 0)
            return pos.Cell.Luminance;
        return (byte)Math.Max(0, maxAdjLight - 1);
    }
    byte GetNextSunLightImmediate(PositionQuery pos, IEnumerable<IntVec3> neighbors)
    {
        byte next, maxAdjLight = 0;

        if (pos.Cell.Opaque)
            next = 0;
        else
        {
            if (pos.Chunk.IsAboveHeightMap(pos.Local))
                next = 15;
            else
            {
                foreach (var n in neighbors)
                {
                    if (!this.TryQueryPosition(n, out var nquery))
                        continue;

                    if (nquery.Cell.Opaque)
                        continue;
                    var l = nquery.Chunk.GetSkylight(nquery.CellIndex);
                    maxAdjLight = Math.Max(maxAdjLight, l);
                }
                next = (byte)Math.Max(0, maxAdjLight - 1);
            }
        }
        return next;
    }
    private void HandleBlockGlobalImmediate(PositionQuery pos)
    {
        this.Queued.Remove(pos.Global);
        var thisLight = pos.Chunk.GetBlockLight(pos.CellIndex);

        var nextLight = this.GetNextBlockLightImmediate(pos);
        pos.Chunk.SetBlockLight(pos, nextLight);

        if (nextLight > thisLight) //if the cell became brighter, queue surrounding cells to spread light to them
        {
            foreach (var n in pos.Global.GetAdjacentLazy())
            {
                if (!this.TryQueryPosition(n, out var npos))
                    continue;
                if (!this.Queued.Contains(npos.Global))
                {
                    this.Queue.Enqueue(npos);
                    this.Queued.Add(npos.Global);
                }
            }
        }

        else if (nextLight < thisLight)//if the cell became darker, spread darkness surrounding cells
        {
            DarkenBlockImmediateWorking(pos);
        }
    }
    void HandleSkyGlobalImmediate(PositionQuery pos)
    {
        var neighbors = pos.Global.GetAdjacentLazy();
        var nextLight = GetNextSunLightImmediate(pos, neighbors);

        var oldLight = pos.Chunk.GetSkylight(pos.CellIndex);
        int d = nextLight - oldLight;

        if (d != 0)
            pos.Chunk.SetSkylight(pos, nextLight);

        if (d > 1)
        {
            foreach (var n in neighbors)
            {
                if (!this.TryQueryPosition(n, out var npos))
                    continue;
                if (!this.Queued.Contains(npos.Global))
                {
                    this.Queue.Enqueue(npos);
                    this.Queued.Add(npos.Global);
                }
            }
        }
        else if (d < -1)
        {
            DarkenImmediateWorking(pos);
        }
    }

    void Refresh(IEnumerable<PositionQuery> vectors)
    {
        this.Queued.Clear();
        this.Queue.Clear();

        foreach (var v in vectors)
        {
            this.Queue.Enqueue(v);
            this.Queued.Add(v.Global);
        }
    }
    bool TryQueryPosition(IntVec3 global, out PositionQuery pos)
    {
        if (this.Cache.TryGetValue(global, out pos))
            return true;

        if (!this.Map.TryQueryPosition(global, out pos))
            return false;

        this.Cache.Add(global, pos);
        return true;
    }

    public void HandleImmediate(IEnumerable<PositionQuery> vectors)
    {
        this.Cache.Clear();

        this.Refresh(vectors);

        while (this.Queue.Count > 0)
        {
            var pos = this.Queue.Dequeue();
            this.Queued.Remove(pos.Global);
            HandleSkyGlobalImmediate(pos);
        }

        this.Refresh(vectors);
        var count = 0;
        var s = Stopwatch.StartNew();
        while (this.Queue.Count > 0)
        {
            HandleBlockGlobalImmediate(this.Queue.Dequeue());
            count++;
        }
        s.Stop();
        $"block: {count} blocks in {s.ElapsedMilliseconds}ms".ToConsole();
    }
}
