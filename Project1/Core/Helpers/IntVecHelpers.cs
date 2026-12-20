using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Helpers;

internal static class IntVecHelpers
{
    extension(IntVec3Local vec)
    {
        public int ToCellIndex()
            => (vec.Z << 8) | ((vec.Y & 15) << 4) | (vec.X & 15);
    }

    extension(IntVec3 vec)
    {
        public int ToCellIndex()
            => (vec.Z << 8) | ((vec.Y & 15) << 4) | (vec.X & 15);

        public int ToGlobalCellIndex()
            => ((vec.X & 0xFFF) << 20) | ((vec.Y & 0xFFF) << 8) | (vec.Z & 0xFF);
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
