using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Helpers;

internal static class IntVecHelpers
{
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
