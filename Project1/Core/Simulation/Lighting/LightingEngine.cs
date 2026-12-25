using Project1.Core.Input.Orders;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Project1.Core.Simulation.Lighting;

public sealed class LightingEngine(MapBase map)
{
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
            //if (pos.Chunk.IsOpaque(pos.CellIndex))
            ////if (pos.Cell.Opaque)
            //    continue;

            ////pos.Chunk.SetBlockLight(pos, pos.Cell.Luminance);
            //pos.Chunk.SetBlockLight(pos, pos.Chunk.GetLuminance(pos.CellIndex));
            if (pos.Chunk.IsOpaque(pos.CellIndex))
                pos.Chunk.SetBlockLight(pos, 0);
            else
                pos.Chunk.SetBlockLight(pos, pos.Chunk.GetLuminance(pos.CellIndex));
            foreach (var n in pos.Global.GetAdjacentLazy())
            {
                if (!this.TryQueryPosition(n, out var npos))
                    continue;
                var nlight = npos.Chunk.GetBlockLight(npos.CellIndex);

                //if (nlight > 0 && !npos.Cell.Opaque)
                if (nlight > 0 && !npos.Chunk.IsOpaque(npos.CellIndex))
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
                    this.Queue.Enqueue(pos);
                    this.Queued.Add(pos.Global);
                    continue;
                }
                nlight = nquery.Chunk.GetSkylight(nquery.CellIndex);

                //if (!nquery.Cell.Opaque)
                if (!nquery.Chunk.IsOpaque(nquery.CellIndex))
                        if (!this.DarkenQueued.Contains(nquery.Global))
                    {
                        this.DarkenQueue.Enqueue(nquery);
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

            //if (nquery.Cell.Opaque)
            if (nquery.Chunk.IsOpaque(nquery.CellIndex))
                continue;
            byte l = nquery.Chunk.GetBlockLight(nquery.CellIndex);
            maxAdjLight = Math.Max(maxAdjLight, l);
        }

        //if (pos.Cell.Opaque)
        if (pos.Chunk.IsOpaque(pos.CellIndex))
            return 0;
        var luminance = pos.Chunk.GetLuminance(pos.CellIndex);
        if (luminance > 0)
            return luminance;
        return (byte)Math.Max(0, maxAdjLight - 1);
    }
    byte GetNextSunLightImmediate(PositionQuery pos)
    {
        byte next, maxAdjLight = 0;

        //if (pos.Cell.Opaque)
        if (pos.Chunk.IsOpaque(pos.CellIndex))
            next = 0;
        else if (pos.Chunk.IsAboveHeightMap(pos.Local))
            next = 15;
        else
        {
            for (int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
            {
                var n = pos.Global + IntVec3.AdjacentIntVec3[i];

                if (!this.TryQueryPosition(n, out var nquery))
                    continue;

                //if (nquery.Cell.Opaque)
                if (nquery.Chunk.IsOpaque(nquery.CellIndex))
                        continue;

                var l = nquery.Chunk.GetSkylight(nquery.CellIndex);
                maxAdjLight = Math.Max(maxAdjLight, l);
            }

            next = (byte)Math.Max(0, maxAdjLight - 1);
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
        var nextLight = GetNextSunLightImmediate(pos);

        var oldLight = pos.Chunk.GetSkylight(pos.CellIndex);
        int d = nextLight - oldLight;

        if (d != 0)
        {
            pos.Chunk.SetSkylight(pos, nextLight);
        }

        if (d > 1)
        {
            long queryTicks = 0;
            long containsTicks = 0;
            long enqueueTicks = 0;
            //foreach (var n in neighbors)
            for (int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
            {

                var n = pos.Global + IntVec3.AdjacentIntVec3[i];
                long queryStart = Stopwatch.GetTimestamp();
                bool found = this.TryQueryPosition(n, out var npos);

                if (!found)
                    continue;

                long containsStart = Stopwatch.GetTimestamp();
                bool alreadyQueued = this.Queued.Contains(npos.Global);

                if (!alreadyQueued)
                {
                    long enqueueStart = Stopwatch.GetTimestamp();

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
        return this.Map.TryQueryPosition(global, out pos);
    }


    public void HandleImmediate(IEnumerable<PositionQuery> vectors)
    {
        Chunk.ResetLightCacheStats();
        this.Refresh(vectors);
        while (this.Queue.Count > 0)
        {
            var pos = this.Queue.Dequeue();
            this.Queued.Remove(pos.Global);
            HandleSkyGlobalImmediate(pos);
        }

        this.Refresh(vectors);
        while (this.Queue.Count > 0)
        {
            HandleBlockGlobalImmediate(this.Queue.Dequeue());
        }
    }
}

//public sealed class LightingEngineOld(MapBase map)
//{
//    long CacheHits;
//    long CacheMisses;
//    long MapQueries;
//    long MapQueryFailures;
//    long SkyCalculationTicks;
//    long SkySetLightTicks;
//    long SkyPropagationTicks;
//    long SkyPropagationQueryTicks;
//    long SkyPropagationContainsTicks;
//    long SkyPropagationEnqueueTicks;
//    long SkyDarkenTicks;
//    long CacheLookupTicks;
//    long MapLookupTicks;
//    long SkyCalculationCount;
//    long SkySetLightCount;
//    long SkyPropagationCount;
//    long SkyDarkenCount;
//    void ResetSkyStats()
//    {
//        SkyCalculationTicks = 0;
//        SkySetLightTicks = 0;
//        SkyPropagationTicks = 0;
//        SkyDarkenTicks = 0;

//        SkyCalculationCount = 0;
//        SkySetLightCount = 0;
//        SkyPropagationCount = 0;
//        SkyDarkenCount = 0;

//        SkyPropagationQueryTicks = 0;
//        SkyPropagationContainsTicks = 0;
//        SkyPropagationEnqueueTicks = 0;

//        CacheLookupTicks = 0;
//        MapLookupTicks = 0;
//    }

//    readonly Dictionary<IntVec3, PositionQuery> Cache = [];
//    long MapQueryTicks;

//    readonly Queue<PositionQuery> DarkenQueue = new();

//    readonly HashSet<IntVec3> DarkenQueued = [];

//    readonly MapBase Map = map;

//    readonly Queue<PositionQuery> Queue = [];

//    readonly HashSet<IntVec3> Queued = [];

//    void DarkenBlockImmediateWorking(PositionQuery origin)
//    {
//        this.DarkenQueue.Clear();
//        this.DarkenQueued.Clear();
//        this.DarkenQueue.Enqueue(origin);
//        this.DarkenQueued.Add(origin.Global);
//        while (DarkenQueue.Count > 0)
//        {
//            var pos = this.DarkenQueue.Dequeue();
//            this.DarkenQueued.Remove(pos.Global);
//            if (pos.Cell.Opaque)
//                continue;

//            pos.Chunk.SetBlockLight(pos, pos.Cell.Luminance);

//            foreach (var n in pos.Global.GetAdjacentLazy())
//            {
//                if (!this.TryQueryPosition(n, out var npos))
//                    continue;
//                var nlight = npos.Chunk.GetBlockLight(npos.CellIndex);

//                if (nlight > 0 && !npos.Cell.Opaque)
//                {
//                    if (!this.DarkenQueued.Contains(npos.Global))
//                    {
//                        this.DarkenQueue.Enqueue(npos);
//                        this.DarkenQueued.Add(npos.Global);
//                    }
//                    else
//                    {
//                        if (!this.Queued.Contains(npos.Global))
//                        {
//                            this.Queue.Enqueue(npos);
//                            this.Queued.Add(npos.Global);
//                        }
//                    }
//                }
//            }
//        }
//    }

//    void DarkenImmediateWorking(PositionQuery origin)
//    {
//        this.DarkenQueue.Clear();
//        this.DarkenQueued.Clear();
//        this.DarkenQueue.Enqueue(origin);
//        this.DarkenQueued.Add(origin.Global);
//        while (this.DarkenQueue.Count > 0)
//        {
//            var pos = this.DarkenQueue.Dequeue();
//            byte nlight;
//            if (pos.Chunk.IsAboveHeightMap(pos.Local))
//                continue;
//            pos.Chunk.SetSkylight(pos, 0);

//            var neighbors = pos.Global.GetAdjacentLazy();
//            foreach (var n in neighbors)
//            {
//                if (!this.TryQueryPosition(n, out var nquery))
//                    continue;
//                if (nquery.Chunk.IsAboveHeightMap(n))
//                {
//                    // force requeue block for brightening even if it was already queued?
//                    this.Queue.Enqueue(pos);
//                    this.Queued.Add(pos.Global);
//                    continue;
//                }
//                nlight = nquery.Chunk.GetSkylight(nquery.CellIndex);

//                if (!nquery.Cell.Opaque)
//                    if (!this.DarkenQueued.Contains(nquery.Global))
//                    {
//                        this.DarkenQueue.Enqueue(nquery);
//                        this.DarkenQueued.Add(nquery.Global);
//                    }
//            }
//        }
//    }

//    byte GetNextBlockLightImmediate(PositionQuery pos)
//    {
//        byte maxAdjLight = 0;

//        foreach (var n in pos.Global.GetAdjacentLazy())
//        {
//            if (!this.TryQueryPosition(n, out var nquery))
//                continue;

//            //if (nquery.Cell.Opaque)
//            if (nquery.Chunk.IsOpaque(nquery.CellIndex))
//                    continue;
//            byte l = nquery.Chunk.GetBlockLight(nquery.CellIndex);
//            maxAdjLight = Math.Max(maxAdjLight, l);
//        }

//        //if (pos.Cell.Opaque)
//        if(pos.Chunk.IsOpaque(pos.CellIndex))
//            return 0;
//        if (pos.Cell.Luminance > 0)
//            return pos.Cell.Luminance;
//        return (byte)Math.Max(0, maxAdjLight - 1);
//    }
//    byte GetNextSunLightImmediate(PositionQuery pos)
//    {
//        byte next, maxAdjLight = 0;
        
//        //if (pos.Cell.Opaque)
//        if (pos.Chunk.IsOpaque(pos.CellIndex))
//            next = 0;
//        else if (pos.Chunk.IsAboveHeightMap(pos.Local))
//            next = 15;
//        else
//        {
//            for (int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
//            {
//                var n = pos.Global + IntVec3.AdjacentIntVec3[i];

//                if (!this.TryQueryPosition(n, out var nquery))
//                    continue;

//                if (nquery.Cell.Opaque)
//                    continue;

//                var l = nquery.Chunk.GetSkylight(nquery.CellIndex);
//                maxAdjLight = Math.Max(maxAdjLight, l);
//            }

//            next = (byte)Math.Max(0, maxAdjLight - 1);
//        }

//        return next;
//    }
    
//    private void HandleBlockGlobalImmediate(PositionQuery pos)
//    {
//        this.Queued.Remove(pos.Global);
//        var thisLight = pos.Chunk.GetBlockLight(pos.CellIndex);

//        var nextLight = this.GetNextBlockLightImmediate(pos);
//        pos.Chunk.SetBlockLight(pos, nextLight);

//        if (nextLight > thisLight) //if the cell became brighter, queue surrounding cells to spread light to them
//        {
//            foreach (var n in pos.Global.GetAdjacentLazy())
//            {
//                if (!this.TryQueryPosition(n, out var npos))
//                    continue;
//                if (!this.Queued.Contains(npos.Global))
//                {
//                    this.Queue.Enqueue(npos);
//                    this.Queued.Add(npos.Global);
//                }
//            }
//        }

//        else if (nextLight < thisLight)//if the cell became darker, spread darkness surrounding cells
//        {
//            DarkenBlockImmediateWorking(pos);
//        }
//    }
//    void HandleSkyGlobalImmediate(PositionQuery pos)
//    {
//        long start = Stopwatch.GetTimestamp();

//        //var neighbors = pos.Global.GetAdjacentLazy();
//        //var nextLight = GetNextSunLightImmediate(pos, neighbors);
//        var nextLight = GetNextSunLightImmediate(pos);
//        SkyCalculationTicks += Stopwatch.GetTimestamp() - start;
//        SkyCalculationCount++;

//        var oldLight = pos.Chunk.GetSkylight(pos.CellIndex);
//        int d = nextLight - oldLight;

//        if (d != 0)
//        {
//            start = Stopwatch.GetTimestamp();

//            pos.Chunk.SetSkylight(pos, nextLight);

//            SkySetLightTicks += Stopwatch.GetTimestamp() - start;
//            SkySetLightCount++;
//        }

//        if (d > 1)
//        {
//            start = Stopwatch.GetTimestamp();
//            long queryTicks = 0;
//            long containsTicks = 0;
//            long enqueueTicks = 0;
//            //foreach (var n in neighbors)
//            for (int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
//            {

//                var n = pos.Global + IntVec3.AdjacentIntVec3[i];
//                long queryStart = Stopwatch.GetTimestamp();
//                bool found = this.TryQueryPosition(n, out var npos);
//                SkyPropagationQueryTicks += Stopwatch.GetTimestamp() - queryStart;

//                if (!found)
//                    continue;

//                long containsStart = Stopwatch.GetTimestamp();
//                bool alreadyQueued = this.Queued.Contains(npos.Global);
//                SkyPropagationContainsTicks += Stopwatch.GetTimestamp() - containsStart;

//                if (!alreadyQueued)
//                {
//                    long enqueueStart = Stopwatch.GetTimestamp();

//                    this.Queue.Enqueue(npos);
//                    this.Queued.Add(npos.Global);

//                    SkyPropagationEnqueueTicks += Stopwatch.GetTimestamp() - enqueueStart;
//                }
//            }
//            SkyPropagationQueryTicks += queryTicks;
//            SkyPropagationContainsTicks += containsTicks;
//            SkyPropagationEnqueueTicks += enqueueTicks;
//            SkyPropagationTicks += Stopwatch.GetTimestamp() - start;
//            SkyPropagationCount++;
//        }
//        else if (d < -1)
//        {
//            start = Stopwatch.GetTimestamp();

//            DarkenImmediateWorking(pos);

//            SkyDarkenTicks += Stopwatch.GetTimestamp() - start;
//            SkyDarkenCount++;
//        }
//    }
    

//    void Refresh(IEnumerable<PositionQuery> vectors)
//    {
//        this.Queued.Clear();
//        this.Queue.Clear();

//        foreach (var v in vectors)
//        {
//            this.Queue.Enqueue(v);
//            this.Queued.Add(v.Global);
//        }
//    }


//    bool TryQueryPosition(IntVec3 global, out PositionQuery pos)
//    {
//        return this.Map.TryQueryPosition(global, out pos);
//    }
   

//    public void HandleImmediate(IEnumerable<PositionQuery> vectors)
//    {
//        Chunk.ResetLightCacheStats();
//        this.Cache.Clear();
//        MapQueryTicks = 0;
//        this.Refresh(vectors);
//        this.ResetSkyStats();
//        var skyCount = 0;
//        var skyWatch = Stopwatch.StartNew();
//        while (this.Queue.Count > 0)
//        {
//            var pos = this.Queue.Dequeue();
//            this.Queued.Remove(pos.Global);
//            HandleSkyGlobalImmediate(pos);
//            skyCount++;
//        }
//        skyWatch.Stop();
//        double ToMs(long ticks) =>
//    ticks * 1000.0 / Stopwatch.Frequency;


//        //Debug.WriteLine($"Sky calculation: {ToMs(SkyCalculationTicks):N1} ms ({SkyCalculationCount:N0})");
//        //Debug.WriteLine($"Sky SetSkylight: {ToMs(SkySetLightTicks):N1} ms ({SkySetLightCount:N0})");
//        //Debug.WriteLine($"Sky propagation: {ToMs(SkyPropagationTicks):N1} ms ({SkyPropagationCount:N0})");

//        //Debug.WriteLine($"Propagation queries:  {ToMs(SkyPropagationQueryTicks):N1} ms");
//        //Debug.WriteLine($"Propagation contains: {ToMs(SkyPropagationContainsTicks):N1} ms");
//        //Debug.WriteLine($"Propagation enqueue:  {ToMs(SkyPropagationEnqueueTicks):N1} ms");

//        //Debug.WriteLine($"Position cache lookup: {ToMs(CacheLookupTicks):N1} ms");
//        //Debug.WriteLine($"Map position lookup:   {ToMs(MapLookupTicks):N1} ms");

//        //Debug.WriteLine($"Sky darkening: {ToMs(SkyDarkenTicks):N1} ms ({SkyDarkenCount:N0})");

//        //$"sky: {skyCount} cells in {skyWatch.ElapsedMilliseconds}ms".ToConsole();

//        this.Refresh(vectors);
//        var count = 0;
//        var s = Stopwatch.StartNew();
//        while (this.Queue.Count > 0)
//        {
//            HandleBlockGlobalImmediate(this.Queue.Dequeue());
//            count++;
//        }
//        s.Stop();
//        //$"block: {count} blocks in {s.ElapsedMilliseconds}ms".ToConsole();
//        //$"Map query time: {TimeSpan.FromSeconds((double)MapQueryTicks / Stopwatch.Frequency).TotalMilliseconds:F1} ms".ToConsole();
//        //$"Position cache: {CacheHits:N0} hits, {CacheMisses:N0} misses".ToConsole();
//        //$"Map queries: {MapQueries:N0}, failures: {MapQueryFailures:N0}".ToConsole();
//        //Chunk.PrintLightCacheStats();
//    }
//}
