using Microsoft.Xna.Framework;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Project1.Core.Systems.WorldGen;

public class MapGenerationContext(MapBase map)
{
    internal MapBase Map = map;
    public float GroundAirThreshold { get; set; }
    internal Dictionary<Chunk, double[]> GradientCache { get; } = [];
    public Random BlockVariationRandomizer { get; } = new();
}

internal static class WorldGenerationSystem
{
    public static IEnumerable<(string Label, Action Action)> GetGenerationTasks(StaticWorld world)
    {
        yield return ("Generating population", world.PopulationManager.Initialize);
    }
}
internal static class MapGenerationSystem
{
    private static double[] GenerateGradientCache(WorldBase world, Chunk chunk)
    {
        var gradientCache = new double[Chunk.Volume];
        var grad = new GradientLowRes(world, chunk.Start.X, chunk.Start.Y);

        for (int z = 0; z < MapBase.MaxHeight; z++)
            for (int j = 0; j < Chunk.Size; j++)
                for (int i = 0; i < Chunk.Size; i++)
                {
                    int index = Chunk.GetCellIndex(i, j, z);
                    gradientCache[index] = grad.GetGradient(i, j, z);
                }

        return gradientCache;
    }
    private static void InitializeChunk(
        MapGenerationContext context,
        Chunk chunk,
        Terraformer terraformer,
        double[] gradient)
    {
        if (terraformer.HasCellInitialization)
        {
            for (int i = 0; i < Chunk.Volume; i++)
            {
                var coords = Chunk.GetLocalFromIndex(i);

                terraformer.Initialize(
                    context,
                    chunk,
                    i,
                    //chunk.Start.X + coords.X,
                    //chunk.Start.Y + coords.Y,
                    //coords.Z,
                    gradient[i]);
            }
            chunk.UpdateHeightMap();
        }
        //chunk.UpdateHeightMap();
    }
    public static IEnumerable<(string Label, Action Action)> GetGenerationTasks(StaticMap map)
    {
        var size = map.Size.Chunks;

        var mutatorlist = map.World.Terraformers.ToList();
        //mutatorlist.ForEach(m => m.SetWorld(map.World));

        var context = new MapGenerationContext(map);
        foreach (var terraformer in mutatorlist)
        {
            terraformer.SetWorld(map.World);
            terraformer.PrepareContext(context);
        }
        var watch = new Stopwatch();
        //var gradCache = new Dictionary<Chunk, double[]>();

        yield return ("Initializing Chunks", () =>
        {
            watch.Start();
            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    var pos = new Vector2(i, j);
                    var chunk = Chunk.Create(map, pos);
                    //gradCache[chunk] = chunk.InitCells2();// WARNING!
                    //gradCache[chunk] = GenerateGradientCache(map.World, chunk);
                    context.GradientCache[chunk] = GenerateGradientCache(map.World, chunk);
                    map.ActiveChunks.Add(MapBase.GetChunkKey(pos), chunk);
                }
            }
            watch.Stop();
            $"chunks initialized in {watch.ElapsedMilliseconds} ms".ToConsole();
        }
        );
        //var swInit = new Stopwatch();
        //var swHeightmap = new Stopwatch();
        //var swFinalize = new Stopwatch();
        var swGenerate = new Stopwatch();
        foreach (var m in mutatorlist)
        {

            yield return ("Applying " + m.Def.LabelReadable, () =>
            {
                watch.Restart();
                //swHeightmap.Reset();
                //swInit.Reset();
                //swFinalize.Reset();
                swGenerate.Reset();
                //swTotal.Restart();
                Parallel.ForEach(map.ActiveChunks.Values, chunk =>
                {
                    var cached = context.GradientCache[chunk];
                    InitializeChunk(context, chunk, m, cached);
                    m.Finally(context, chunk);
                });
                //foreach (var chunk in map.ActiveChunks.Values)
                //{
                    
                //    var cached = context.GradientCache[chunk];
                //    swInit.Start();
                //    InitializeChunk(context, chunk, m, cached);
                //    swInit.Stop();
                //    swFinalize.Start();
                //    m.Finally(context, chunk);
                //    swFinalize.Stop();
                //}
                swGenerate.Start();
                m.Generate(context, map);
                swGenerate.Stop();
                //swTotal.Stop();
                //$"{m} initialized in {swInit.ElapsedMilliseconds} ms".ToConsole();
                //$"{m} finalized in {swFinalize.ElapsedMilliseconds} ms".ToConsole();
                $"{m} map-wide post-process in {swGenerate.ElapsedMilliseconds} ms".ToConsole();
                //$"{m} finished in {swTotal.ElapsedMilliseconds} ms".ToConsole();

                watch.Stop();
                $"{m} finished in {watch.ElapsedMilliseconds} ms".ToConsole();
            }
            );

        }
        yield return ("Updating heightmap", () =>
        {
            watch.Restart();
            foreach(var chunk in map.ActiveChunks.Values)
            {
                chunk.FlushDirtyHeightmapColumns();
            }
            watch.Stop();
            $"dirty heightmap columns flushed in {watch.ElapsedMilliseconds} ms".ToConsole();
        }
        );

        yield return ("Post processing chunks???", () =>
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
        }
    }
}
