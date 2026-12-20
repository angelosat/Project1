using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core;

public readonly record struct CellId(int Value)
{
    internal static readonly CellId Null = new(0);
    public static implicit operator CellId(int v) => new(v);
    public static implicit operator int(CellId v) => v.Value;

    public int Z => Value / Chunk.SizeSquared;
    public int Y => Value / Chunk.Size % Chunk.Size;
    public int X => Value % Chunk.Size;

    public IntVec3Local Local => new(X, Y, Z);
    public IntVec3 GetGlobal(Chunk chunk) => Local.ToGlobal(chunk);

    public static IntVec3 ToGlobal(int index, Chunk chunk)
        => new (
            chunk.Start.X + (index & 15),
            chunk.Start.Y + ((index >> 4) & 15),
            index >> 8);

    public static int GetZ(int index)
        => index >> 8;

    //=> new(
    //    chunk.Start.X + index % Chunk.Size,
    //    chunk.Start.Y + index / Chunk.Size % Chunk.Size,
    //    index / Chunk.SizeSquared);

}
