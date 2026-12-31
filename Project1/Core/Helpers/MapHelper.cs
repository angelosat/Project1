using Microsoft.Xna.Framework;
using Project1.Core.Networking;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;
using Project1.Framework.Helpers;

namespace Project1.Core.Helpers
{
    static public class MapHelper
    {
        static public bool LineOfSight(MapBase map, int x0, int y0, int z0, int x1, int y1, int z1, Func<MapBase, IntVec3, bool> check, out List<IntVec3> points)
        {
            points = LineHelper.Plot3dThickFrom2d(x0, y0, x1, y1, z1);

            foreach (var p in points)
            {
                // if blocked return false
                if (check(map, p))
                    return false;
            }
            return true;
        }

        //static public IEnumerable<Vector3> FloodFill(this MapBase map, Vector3 begin)
        //{
        //    var discovered = new HashSet<Vector3>();
        //    var current = begin;
        //    var cell = map.GetCell(current);
        //    discovered.Add(current);
        //    if (cell.IsRoomBorder)
        //        throw new Exception();
        //    var tohandle = new Queue<Vector3>();
        //    tohandle.Enqueue(current);
        //    yield return current;
        //    while (tohandle.Any())
        //    {
        //        current = tohandle.Dequeue();
        //        foreach (var n in current.GetAdjacentLazy())
        //        {
        //            if (discovered.Contains(n))
        //                continue;
        //            if (map.TryGetCell(n, out var ncell))
        //            {
        //                yield return n;
        //                if (!ncell.IsRoomBorder)
        //                {
        //                    tohandle.Enqueue(n);
        //                    discovered.Add(n);
        //                }
        //            }
        //            else
        //            {

        //            }
        //        }
        //    }
        //}

        public static IntVec2 GetChunkCoords(this Vector3 global)
        {
            int chunkX = (int)Math.Floor(Math.Round(global.X) / Chunk.Size);
            int chunkY = (int)Math.Floor(Math.Round(global.Y) / Chunk.Size);
            return new IntVec2(chunkX, chunkY);
        }

        static public bool IsWithinChunkBounds(this Vector3 local)
        {
            return !(local.X < 0 || local.X > Chunk.Size - 1 || local.Y < 0 || local.Y > Chunk.Size - 1 || local.Z < 0 || local.Z > MapBase.MaxHeight - 1);

        }
        static public bool IsWithinChunkBounds(this IntVec3 local)
        {
            return !(local.X < 0 || local.X > Chunk.Size - 1 || local.Y < 0 || local.Y > Chunk.Size - 1 || local.Z < 0 || local.Z > MapBase.MaxHeight - 1);

        }
        static public bool IsZWithinBounds(this Vector3 local)
        {
            return !(local.Z < 0 || local.Z > MapBase.MaxHeight - 1);
        }
        static public bool IsZWithinBounds(this IntVec3 local)
        {
            return !(local.Z < 0 || local.Z > MapBase.MaxHeight - 1);
        }
    }
}
