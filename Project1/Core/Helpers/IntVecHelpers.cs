using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Helpers;

public readonly struct AdjacentCellEnumerator
{
    private readonly MapBase map;
    private readonly IntVec3 origin;

    public AdjacentCellEnumerator(MapBase map, IntVec3 origin)
    {
        this.map = map;
        this.origin = origin;
    }

    public Enumerator GetEnumerator() => new(this.map, this.origin);

    public struct Enumerator
    {
        private readonly MapBase map;
        private readonly Chunk originChunk;
        private readonly IntVec3 origin;
        private int index;

        public (IntVec3 Global, Chunk Chunk, Cell Cell, CellId CellIndex) Current
        {
            get;
            private set;
        }

        public Enumerator(MapBase map, IntVec3 origin)
        {
            this.map = map;
            this.origin = origin;
            this.index = -1;
            this.Current = default;

            map.TryGetAll(origin, out this.originChunk, out _, out CellId _);
        }

        public bool MoveNext()
        {
            if (this.originChunk == null)
                return false;

            while (++this.index < IntVec3.AdjacentIntVec3.Length)
            {
                var global = this.origin + IntVec3.AdjacentIntVec3[this.index];

                if (global.Z < 0 || global.Z >= MapBase.MaxHeight)
                    continue;

                Chunk chunk;
                Cell cell;
                CellId cellIndex;

                if (this.originChunk.Contains(global))
                {
                    chunk = this.originChunk;
                    cell = chunk.GetLocalCell(global, out cellIndex);
                }
                else if (!this.map.TryGetAll(global, out chunk, out cell, out cellIndex))
                {
                    continue;
                }

                this.Current = (global, chunk, cell, cellIndex);
                return true;
            }

            return false;
        }
    }
}

public readonly struct AdjacentIntVec3(IntVec3 origin)
{
    public Enumerator GetEnumerator() => new(origin);

    public struct Enumerator(IntVec3 origin)
    {
        private int index = -1;

        public IntVec3 Current { get; private set; }

        public bool MoveNext()
        {
            if (++index >= IntVec3.AdjacentIntVec3.Length)
                return false;

            Current = origin + IntVec3.AdjacentIntVec3[index];
            return true;
        }
    }
}

internal static class IntVecHelpers
{
    extension(IntVec3Local vec)
    {
        public int ToCellIndex()
            => (vec.Z << 8) | ((vec.Y & 15) << 4) | (vec.X & 15);
    }

    extension(IntVec3 vec)
    {
        public AdjacentIntVec3 Adjacent => new(vec);
        //public IntVec3[] Adjacent
        //{
        //    get
        //    {
        //        var adj = new IntVec3[IntVec3.AdjacentIntVec3.Length];
        //        for (int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
        //            adj[i] = vec + IntVec3.AdjacentIntVec3[i];
        //        return adj;
        //    }
        //}
        public int ToCellIndex()
            => (vec.Z << 8) | ((vec.Y & 15) << 4) | (vec.X & 15);
    }

    public static IntVec3 ToGlobal(this IntVec3 vec, Chunk chunk)
    {
        return new IntVec3(chunk.Start.X + vec.X, chunk.Start.Y + vec.Y, vec.Z);
    }

    public static IntVec3 ToLocal(this IntVec3 vec)
    {
        var lx = vec.X & 15;
        var ly = vec.Y & 15;
        return new IntVec3(lx, ly, vec.Z);
    }

    public static IntVec2 GetChunkCoords(this IntVec2 vec)
    {
        int chunkX = vec.X / Chunk.Size;
        int chunkY = vec.Y / Chunk.Size;
        return new IntVec2(chunkX, chunkY);
    }

   
}
