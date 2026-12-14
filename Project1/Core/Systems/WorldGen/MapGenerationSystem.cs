using Microsoft.Xna.Framework;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Project1.Core.Systems.WorldGen;

internal static class WorldGenerationSystem
{
    public static IEnumerable<(string Label, Action Action)> GetGenerationTasks(StaticWorld world)
    {
        yield return ("Generating population", world.PopulationManager.Initialize);
    }
}
internal static class MapGenerationSystem
{
    public static IEnumerable<(string Label, Action Action)> GetGenerationTasks(StaticMap map)
    {
        var size = map.Size.Chunks;
        var max = size * size;
        var mutatorlist = map.World.Terraformers.ToList();
        mutatorlist.ForEach(m => m.SetWorld(map.World));
        var watch = new Stopwatch();
        //var gradCache = new Dictionary<Chunk, Dictionary<IntVec3Local, double>>();
        var gradCache = new Dictionary<Chunk, double[]>();
        yield return ("Initializing Chunks", () =>
        {
            watch.Start();
            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    var pos = new Vector2(i, j);
                    var chunk = Chunk.Create(map, pos);
                    gradCache[chunk] = chunk.InitCells2();// WARNING!
                    map.ActiveChunks.Add(StaticMap.GetChunkKey(pos), chunk);
                }
            }
            watch.Stop();
            $"chunks initialized in {watch.ElapsedMilliseconds} ms".ToConsole();
        }
        );
        //var gradients = gradCache.SelectMany(c => c.Value.Select(cc => (cc.Key.ToGlobal(c.Key), cc.Value))).ToDictionary(c => c.Item1, c => c.Value);

        foreach (var m in mutatorlist)
        {
            yield return ("Applying " + m.Def.LabelReadable, () =>
            {
                watch.Restart();
                foreach (var chunk in map.ActiveChunks.Values)
                {
                    var cached = gradCache[chunk];
                    chunk.InitCells3(m, cached);
                    m.Finally(chunk, cached);
                }
                m.Generate(map);
                watch.Stop();

                $"{m} finished in {watch.ElapsedMilliseconds} ms".ToConsole();
            }
            );
        }

        //foreach (var a in map.InitChunksNew())
        //    yield return a;
        yield return ("Post processing chunks", () =>
        {
            var sw = Stopwatch.StartNew();
            map.ResetChunkEdges();
            $"chunk edges reset in {sw.ElapsedMilliseconds} ms".ToConsole();
        }
        );
        yield return ("Initializing Regions", map.Regions.Init);


        foreach (var a in finishCreatingNew())
            yield return a;

        yield return ("Detecting undiscovered areas", () => map.InitUndiscoveredAreas(null));

        IEnumerable<(string, Action)> finishCreatingNew()
        {
            Stopwatch watch;

            yield return ("Calculating light", () =>
            {
                watch = Stopwatch.StartNew();
                map.InitializeLight();
                watch.Stop();
                $"light updated in {watch.ElapsedMilliseconds} ms".ToConsole();
            }
            );
            yield return ("Generating plants", () =>
            {
                watch = Stopwatch.StartNew();
                watch.Stop();
                $"plants generated in {watch.ElapsedMilliseconds} ms".ToConsole();
            }
            );
        }
    }
}
