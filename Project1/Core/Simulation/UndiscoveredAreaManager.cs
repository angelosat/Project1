using Project1.Core.Blocks;
using Project1.Core.Helpers;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Project1.Core.Simulation;

class UndiscoveredAreaManager
{
    readonly MapBase Map;
    public UndiscoveredAreaManager(MapBase map)
    {
        this.Map = map;
        this.Map.Events.ListenTo<CellsInvalidatedEvent>(HandleBlocksChanged);
    }
    bool Valid;// = true;
    public void Init()
    {
        //if (this.Map.Net.IsClient)
        //    return; // if i'm saving the discovered property of cells, it means that i load and send the data to clients. no need for clients to initialize undiscovered areas themselves
        if (!this.Valid)
        {
            var watch = Stopwatch.StartNew();
            FloodFill(this.Map, false);
            watch.Stop();
            $"undiscovered areas initialized in {watch.ElapsedMilliseconds} ms".ToConsole();
        }
        this.Valid = true;
    }
    public static void FloodFill(MapBase map, bool invalidate)
    {
        var current = new IntVec3(0, 0, MapBase.MaxHeight - 1);
        FloodFill(map, current, true, invalidate);
    }
    public static void FloodFill(MapBase map, IntVec3 begin, bool value, bool invalidate)
    {
        var current = begin;
        var cell = map.GetCell(current);
        //if (cell.Discovered == value)
        if(map.GetCellDiscovered(current) == value)
            throw new Exception(); // was a test
        //cell.Discovered = value;
        map.SetCellDiscovered(current, value, invalidate);
        // i don't need to invalidate slices during game load
        if(invalidate)
            map.GetChunk(begin).InvalidateSlice(begin.Z);
        if (cell.Block != BlockDefOf.Air.Block)
            return;
        var tohandle = new Queue<IntVec3>();
        tohandle.Enqueue(current);
        while (tohandle.Count != 0)
        {
            current = tohandle.Dequeue();
            foreach (var offset in IntVec3.AdjacentIntVec3)
            {
                var n = current + offset;
                //if (map.TryGetAll(n, out var nchunk, out var ncell) && !ncell.Discovered)
                if (map.TryGetAll(n, out var nchunk, out var ncell, out CellId _) && 
                    //!ncell.Discovered)
                    !map.GetCellDiscovered(n))
                    {
                    //ncell.Discovered = true;
                    map.SetCellDiscovered(n, true, invalidate);
                    // i don't need to invalidate slices during game load
                    if (invalidate)
                        nchunk.InvalidateSlice(n.Z);
                    if (!ncell.IsRoomBorder)
                        tohandle.Enqueue(n);
                }
            }
        }
    }

    public void Write(IDataWriter w)
    {
        w.Write(this.Valid);
    }
    public UndiscoveredAreaManager Read(IDataReader r)
    {
        this.Valid = r.ReadBoolean();
        return this;
    }
    public SaveTag Save(string name)
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        this.Valid.Save(tag, "Valid");
        return tag;
    }
    internal void Load(SaveTag tag)
    {
        tag.TryGetTagValue("Valid", ref this.Valid);
    }
    void HandleBlocksChanged(CellsInvalidatedEvent e)
    {
        if(this.Map == e.Map)
            foreach (var pos in e.Positions)
                Handle(e.Map, pos);
    }

    private void Handle(MapBase map, IntVec3 global)
    {
        if (map.TryGetCell(global, out var gc))
            //if (!gc.Discovered)
            if (!map.GetCellDiscovered(global))
                    return;
        foreach (var n in global.GetNeighbors())
            if (map.TryGetCell(n, out var nc) && 
                //!nc.Discovered)
                map.GetCellDiscovered(n))
                FloodFill(map, n, true, invalidate: true);
    }
}
