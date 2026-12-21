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
        //if (!map.TryGetAll(current, out var chunk, out var cell, out CellId index))
        if (!map.TryGetAllInt(current.X, current.Y, current.Z, out var chunk, out int index))
            return;

        if (chunk.GetDiscovered(index) == value)
            //throw new Exception();
            return;

        chunk.SetDiscovered(index, value);//, invalidate);

        if (invalidate)
            chunk.InvalidateSlice(current.Z);

        //if (cell.Block != BlockDefOf.Air.Block)
        if (chunk.GetBlockDef(index) != BlockDefOf.Air)
                return;

        var tohandle = new Queue<IntVec3>();
        tohandle.Enqueue(current);
        while (tohandle.Count != 0)
        {
            current = tohandle.Dequeue();
            foreach (var offset in IntVec3.AdjacentIntVec3)
            {
                var n = current + offset;

                if (!map.TryGetAllInt(n.X, n.Y, n.Z, out var nchunk, out int nindex))
                    continue;

                if (nchunk.GetDiscovered(nindex))
                    continue;

                nchunk.SetDiscovered(nindex, true);//, invalidate);

                if (invalidate)
                    nchunk.InvalidateSlice(n.Z);

                //if (!ncell.IsRoomBorder)
                if (!nchunk.GetBlock(nindex).IsRoomBorder)
                        tohandle.Enqueue(n);
            }
        }
    }

    static void Reveal(MapBase map, IntVec3 origin)
        => FloodFill(map, origin, true, true);
    //{
    //    var current = origin;
    //    //if (!map.TryGetAll(current, out var chunk, out var cell, out CellId index))
    //    if (!map.TryGetAllInt(current.X, current.Y, current.Z, out var chunk, out int index))
    //        return;

    //    if (chunk.GetDiscovered(index))
    //        throw new Exception();

    //    chunk.SetDiscovered(index, true);//, true);

    //    //if (invalidate)
    //        chunk.InvalidateSlice(current.Z);

    //    //if (cell.Block != BlockDefOf.Air.Block)
    //    if (chunk.GetBlockDef(index) != BlockDefOf.Air)
    //        return;

    //    var tohandle = new Queue<IntVec3>();
    //    tohandle.Enqueue(current);
    //    while (tohandle.Count != 0)
    //    {
    //        current = tohandle.Dequeue();
    //        foreach (var offset in IntVec3.AdjacentIntVec3)
    //        {
    //            var n = current + offset;

    //            if (!map.TryGetAllInt(n.X, n.Y, n.Z, out var nchunk, out int nindex))
    //                continue;

    //            if (nchunk.GetDiscovered(nindex))
    //                continue;

    //            nchunk.SetDiscovered(nindex, true);//, true);

    //            //if (invalidate)
    //            nchunk.InvalidateSlice(n.Z);

    //            //if (!ncell.IsRoomBorder)
    //            if (!nchunk.GetBlock(nindex).IsRoomBorder)
    //                tohandle.Enqueue(n);
    //        }
    //    }
    //}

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
        if (map.TryGetAllInt(global, out var chunk, out var cell))
            if (!chunk.GetDiscovered(cell))
                    return;
        foreach (var n in global.GetNeighbors())
            if (map.TryGetAllInt(n, out var nchunk, out int ncell) &&
                !nchunk.GetDiscovered(ncell))
                Reveal(map, n);
    }
}
