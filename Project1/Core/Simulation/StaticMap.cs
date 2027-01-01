using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.AI;
using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Map;
using Project1.Core.Networking;
using Project1.Core.Rendering;
using Project1.Core.Screens;
using Project1.Core.Simulation.Physics;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Plants;
using Project1.Core.Towns;
using Project1.Core.UI.Hud;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Project1.Core.Simulation;

public sealed class StaticMap : MapBase, ITooltippable
{
    public override float LoadProgress => this.ActiveChunks.Count / (float)(this.Size.Chunks * this.Size.Chunks);
    public Color? TooltipColor => null;


   
    public int CellsPerAxis;
    //public byte SkyDarkness = 0, SkyDarknessMax = 13;
    public Color AmbientColor = Color.Blue;//Color.MidnightBlue; //Color.RoyalBlue;//Color.MidnightBlue; //Color.MediumPurple; //Color.Lerp(Color.White, Color.Cornsilk, 0.5f);
    public bool Lighting = true;
    public int TickLengthSeconds = (int)(60 * 1.44f); // one tick is 1.44 ingame minutes
    public double DayTimeNormal = 0;
    public IntVec2 Global;
    public static int VisibleCellCount = 0;
    public Game1 game;
    public bool hasClicked = false;
    public const double GroundDensity = 0.1;
    public string Name;
    public Texture2D[] Thumbnails;
    public MapThumb Thumb;
    readonly UndiscoveredAreaManager UndiscoveredAreaManager;
    internal void Init()
    {
        this.Town.Init();
    }
    internal IntVec3 GetRandomEdgeCell()
    {
        var i = (int)(this.Size.Blocks * this.Random.NextDouble());
        var j = this.Random.Roll(.5f) ? 0 : this.Size.Blocks - 1;
        var vec2 = this.Random.Roll(.5f) ? new IntVec2(i, j) : new IntVec2(j, i);
        return new IntVec3(vec2.X, vec2.Y, this.GetHeightmapValue(vec2.X, vec2.Y));
    }
    public override bool AddChunk(Chunk chunk)
    {
        this.ActiveChunks.Add(GetChunkKey(chunk.MapCoords), chunk);
        // sort chunks back to front to prevent glitches with semi-transparent blocks on chunk edges
        //this.ActiveChunks = this.ActiveChunks.OrderBy(c => c.Key.X + c.Key.Y).ToDictionary(i => i.Key, i => i.Value);
        return true;
    }
    public StaticMap(StaticWorld world, string name = "")
    {
        this.World = world;
        this.LightingEngine = new(this);
        this.LightingEngineBucket = new(this);
        //this.Camera = new Renderer(Game1.Bounds.Width, Game1.Bounds.Height);
        this.Name = name;
        this.Thumbnails = new Texture2D[3];
        this.Town = new Town(this);
        this.Regions = new RegionManager(this);
        //this.Stockpiles = new(this);
        this.Hauling = new(this);
        this.EntityTracker = new(this);
        this.Doors = new(this);
        //this.Conversations = new(this);
        this.UndiscoveredAreaManager = new UndiscoveredAreaManager(this);
        this.ParticleManager = new Graphics.Particles.ParticleManager(this);
        this.Reservations = new(this);

        this.Comps.AddRange(
            //this.Stockpiles,
            this.Hauling,
            this.EntityTracker,
            this.Doors,
            this.Reservations
            );

        //this.Comps.AddRange(this.Conversations);

        this.SimulationSystems.Add(new BlockLifecycleSystem(this));
        this.SimulationSystems.Add(new EntityLifecycleSystem(this));
        this.SimulationSystems.Add(new BehaviorSystem(this));
        this.SimulationSystems.Add(new FallDamageSystem(this));
        this.SimulationSystems.Add(new SupportSystem(this));
        //this.SimulationSystems.Add(new LootSystem(this));
        this.SimulationSystems.Add(new PlantLifeCycleSystem(this));

        this.Collisions = new CollisionSystem(this);
        this.SimulationSystems.Add(this.Collisions);
    }
    public StaticMap(StaticWorld world, Vector2 coords, string name = "")
        : this(world, name)
    {
        this.Coordinates = coords;
        this.Size = MapSize.Default;
        this.Global = this.Coordinates * this.Size.Blocks;
        this.Thumb = new MapThumb(this);
    }
    public StaticMap(StaticWorld world, string name, Vector2 coords, MapSize size)
        : this(world, name)
    {
        this.World = world;
        this.Coordinates = coords;
        this.Size = size;
        this.Global = this.Coordinates * this.Size.Blocks;
        this.Thumb = new MapThumb(this);
    }
    public void AddTime()
    {
        this.DayTimeNormal = this.GetDayTimeNormal();
    }
   
    #region Updating
    public override void Validate()
    {
        IconOffset = (float)Math.Sin(this.World.CurrentTick / Ticks.PerSecond);
        this.Sunlight = 1 - (float)this.GetDayTimeNormal();
        this.TryPerformQueuedRandomBlockUpdates();
        this.CalculateAmbientColor();
        foreach (var chunk in this.ActiveChunks.Values.ToList())
            chunk.Validate();

        this.Town.Update();
    }

    private void TryPerformQueuedRandomBlockUpdates()
    {
        while (this.RandomBlockUpdateQueue.Count != 0)
        {
            var global = this.RandomBlockUpdateQueue.Peek();
            //var cell = this.GetCell(global);
            //if (cell == null)
            //{
            //    continue;
            //}
            var block = this.GetBlockDef(global);
            block.Block.RandomBlockUpdate(this.Net, global, null);// cell);
            this.RandomBlockUpdateQueue.Dequeue();
        }
    }
    public override void Tick()
    {
        this.AddTime();
        this.Regions.Update();
        this.TickChunks();
        this.TickComps();
        this.TickSystems();
        this.Town.Tick();
    }
    private void TickComps()
    {
        foreach (var comp in this.Comps)
            comp.Tick();
    }

    private void TickSystems()
    {
        foreach (var sys in this.SimulationSystems)
            sys.Tick();
    }

    private void TickChunks()
    {
        foreach (var chunk in this.ActiveChunks.Values.ToList())
            chunk.Tick();
    }

    #endregion

    #region Drawing

    public override void DrawBlocks(MySpriteBatch sb, RenderContext ctx, EngineArgs a)
    {
        var copyOfActiveChunks = new Dictionary<int, Chunk>(this.ActiveChunks);
        Vector3? playerGlobal = null;
        var hiddenRects = new List<Rectangle>();
        var camera = ctx.Camera;
        var renderer = ctx.Renderer;
        var view = ctx.View;
        //ctx.MapViewport.Settings.UpdateMaxDrawLevel(this);

        foreach (var chunk in copyOfActiveChunks)
        {
            //var chunkBounds = camera.GetScreenBounds(chunk.Value.Start.X + Chunk.Size / 2, chunk.Value.Start.Y + Chunk.Size / 2, MaxHeight / 2, Chunk.Bounds);
            var chunkBounds = view.GetScreenBounds(chunk.Value.Start.X + Chunk.Size / 2, chunk.Value.Start.Y + Chunk.Size / 2, MaxHeight / 2, Chunk.Bounds);
            if (!ctx.Viewport.Intersects(chunkBounds))
                continue;
            renderer.DrawChunk(sb, this, chunk.Value, playerGlobal, hiddenRects, a);
        }
    }

    //public override void DrawObjects(MySpriteBatch sb, RenderContext ctx, SceneState scene)
    //{
    //    var camera = ctx.Camera;
    //    var view = ctx.View;
    //    foreach (var chunk in this.ActiveChunks)
    //    {
    //        //var chunkBounds = camera.GetScreenBounds(chunk.Value.Start.X + Chunk.Size / 2, chunk.Value.Start.Y + Chunk.Size / 2, MaxHeight / 2, Chunk.Bounds);
    //        var chunkBounds = view.GetScreenBounds(chunk.Value.Start.X + Chunk.Size / 2, chunk.Value.Start.Y + Chunk.Size / 2, MaxHeight / 2, Chunk.Bounds);
    //        if (view.Intersects(chunkBounds))
    //            chunk.Value.DrawObjects(sb, ctx, Controller.Instance, scene);
    //    }
    //}

    public override void DrawInterface(SpriteBatch sb, MapView viewport)
    {
        var camera = viewport.Camera;
        var copyOfActiveChunks = new Dictionary<int, Chunk>(this.ActiveChunks);
        foreach (var chunk in copyOfActiveChunks)
        {
            //Rectangle chunkBounds = camera.GetScreenBounds(chunk.Value.Start.X + Chunk.Size / 2, chunk.Value.Start.Y + Chunk.Size / 2, MaxHeight / 2, Chunk.Bounds);  //chunk.Value.GetBounds(camera);
            var chunkBounds = viewport.GetScreenBounds(chunk.Value.Start.X + Chunk.Size / 2, chunk.Value.Start.Y + Chunk.Size / 2, MaxHeight / 2, Chunk.Bounds);  //chunk.Value.GetBounds(camera);
            if (viewport.Viewport.Intersects(chunkBounds))
                chunk.Value.DrawInterface(sb, viewport);
            //Game1.Instance.Effect.Parameters["SourceRectangle"].SetValue(new Vector4(0, 0, 1, 1));
        }
        //Game1.Instance.Effect.Parameters["SourceRectangle"].SetValue(new Vector4(0, 0, 1, 1));
        this.Town.DrawUI(sb, viewport);
    }

    #endregion

    public override string GetFullPath()
    {
        return GlobalVars.SaveDir + @"Worlds\Static\" + this.World.Name + @" \" + this.GetFolderName() + @"\";
    }
    public override string GetFolderName()
    {
        return this.Coordinates.X.ToString() + "." + this.Coordinates.Y.ToString();
    }

    public override SaveTag Save()
    {
        return this.SaveToTag();
    }

    SaveTag SaveToTag()
    {
        var mapTag = new SaveTag(SaveTag.Types.Compound, "Map");

        mapTag.Add(new SaveTag(SaveTag.Types.Int, "X", (int)this.Coordinates.X));
        mapTag.Add(new SaveTag(SaveTag.Types.Int, "Y", (int)this.Coordinates.Y));
        mapTag.Add(new SaveTag(SaveTag.Types.String, "Name", this.Name));
        this.CurrentTick.Save(mapTag, "CurrentTick");
        mapTag.Add(this.Town.Save("Town"));

        mapTag.Add(new SaveTag(SaveTag.Types.String, "Size", this.Size.Name));

        SaveTag playerTag = new SaveTag(SaveTag.Types.Compound, "Player");
        mapTag.Add(playerTag);

        var chunkstags = this.SaveChunks();
        mapTag.Add(chunkstags);

        var sw = Stopwatch.StartNew();
        mapTag.Add(this.UndiscoveredAreaManager.Save("UndiscoveredAreas"));
        sw.Stop();
        $"undiscovered areas saved in {sw.ElapsedMilliseconds} ms".ToConsole();
        sw.Stop();

        mapTag.Add(this.RandomOrderedChunkIndices.Save("_RandomOrderedChunkIndices")); //save the property to force it to initialize if it's not already

        return mapTag;
    }
    private SaveTag SaveChunks()
    {
        var chunkstags = new SaveTag(SaveTag.Types.List, "Chunks", SaveTag.Types.Compound);
        foreach (var ch in this.ActiveChunks)
        {
            var chtag = new SaveTag(SaveTag.Types.Compound);
            //chtag.Add(ch.Key.Save("Key"));
            chtag.Add(ch.Value.MapCoords.Save("Key"));
            chtag.Add(ch.Value.SaveToTag());
            chunkstags.Add(chtag);
        }
        return chunkstags;
    }
    public IEnumerable<(string Label, Action Action)> LoadChunksNew(SaveTag tag)
    {
        ChunkSerializer.ResetLoadDiagnostics();

        var list = tag.Value as List<SaveTag>;

        var tasks = new List<(string Label, Action Action)>(list.Count + 2);
        tasks.Add((
    "Loading chunks",
    () =>
    {
        foreach (var item in list)
        {
            var key = item["Key"].LoadVector2();
            var chunk = Chunk.Load(this, key, item["Chunk"]);
            this.ActiveChunks.Add(GetChunkKey(key), chunk);
        }
    }
        ));
        //foreach (var item in list)
        //{
        //    var key = item["Key"].LoadVector2();

        //    tasks.Add((
        //        $"Loading chunk {key.X} {key.Y}",
        //        () =>
        //        {
        //            var chunk = Chunk.Load(this, key, item["Chunk"]);
        //            this.ActiveChunks.Add(GetChunkKey(key), chunk);
        //        }
        //    ));
        //}

        tasks.Add((
            "Initializing chunks",
            () =>
            {
                this.InitChunks();

                foreach (var entity in this.Entities)
                    entity.OnAttachedToMap();
            }
        ));

        tasks.Add((
            "Finalizing chunk loading",
            () => ChunkSerializer.PrintLoadDiagnostics()));

        return tasks;
    }
    public void LoadChunks(SaveTag tag)
    {
        ChunkSerializer.ResetLoadDiagnostics();

        this.LoadChunksSequential(tag);
        //this.LoadChunksParallel(tag);

        ChunkSerializer.PrintLoadDiagnostics();
    }
    void LoadChunksParallel(SaveTag tag)
    {
        var sw = Stopwatch.StartNew();
        var list = tag.Value as List<SaveTag>;

        var chunks = new (int key, Chunk chunk)[list.Count];

        Parallel.For(0, list.Count, i =>
        {
            var item = list[i];
            var key = item["Key"].LoadVector2();

            chunks[i] = (
                GetChunkKey(key),
                Chunk.Load(this, key, item["Chunk"])
            );
        });

        foreach (var (key, chunk) in chunks)
            this.ActiveChunks.Add(key, chunk);

        this.InitChunks();

        foreach (var entity in this.Entities)
            entity.OnAttachedToMap();

        sw.Stop();
        $"[PARALLEL] loaded {list.Count} chunks in {sw.Elapsed.TotalMilliseconds} ms".ToConsole();
    }
    void LoadChunksSequential(SaveTag tag)
    {
        var sw = Stopwatch.StartNew();

        var list = tag.Value as List<SaveTag>;
        foreach (var item in list)
        {
            var key = item["Key"].LoadVector2();
            var chunk = Chunk.Load(this, key, item["Chunk"]);
            this.ActiveChunks.Add(GetChunkKey(key), chunk);
        }
        this.InitChunks();
        foreach (var entity in this.Entities)
            entity.OnAttachedToMap();
        sw.Stop();
        $"[SEQUENTIAL] loaded {list.Count} chunks in {sw.Elapsed.TotalMilliseconds} ms".ToConsole();
    }
    public override void GenerateThumbnails()
    {
        this.GenerateThumbnails(this.GetFullPath());
    }
    public override void GenerateThumbnails(string fullMapDir)
    {
        if (!Directory.Exists(fullMapDir))
            Directory.CreateDirectory(fullMapDir);

        if (this.ActiveChunks.Count > 0)
        {
            using Texture2D thumbnail = this.GetThumbnail();
            using (var stream = new FileStream(fullMapDir + "thumbnailSmall.png", FileMode.OpenOrCreate))
            {
                thumbnail.SaveAsPng(stream, thumbnail.Width, thumbnail.Height);
                stream.Close();
            }
            using (var stream = new FileStream(fullMapDir + "thumbnailSmaller.png", FileMode.OpenOrCreate))
            {
                thumbnail.SaveAsPng(stream, thumbnail.Width / 2, thumbnail.Height / 2);
                stream.Close();
            }
            using (var stream = new FileStream(fullMapDir + "thumbnailSmallest.png", FileMode.OpenOrCreate))
            {
                thumbnail.SaveAsPng(stream, thumbnail.Width / 4, thumbnail.Height / 4);
                stream.Close();
            }
        }
    }
    internal override void OnHudCreated(Hud hud)
    {
        this.Town.OnHudCreated(hud);
    }
    public IEnumerable<(string Label, Action Action)> GetChunkLoadingTasks(SaveTag tag)
    {
        var list = tag.Value as List<SaveTag>;

        var tasks = new List<(string Label, Action Action)>(list.Count + 4);

        tasks.Add((
            "Preparing chunk loading",
            () => ChunkSerializer.ResetLoadDiagnostics()));

        foreach (var item in list)
        {
            var key = item["Key"].LoadVector2();

            tasks.Add((
                $"Loading chunk {key.X} {key.Y}",
                () =>
                {
                    var chunk = Chunk.Load(this, key, item["Chunk"]);
                    this.ActiveChunks.Add(GetChunkKey(key), chunk);
                }
            ));
        }

        tasks.Add((
            "Initializing chunks",
            () => this.InitChunks()));

        tasks.Add((
            "Attaching entities",
            () =>
            {
                foreach (var entity in this.Entities)
                    entity.OnAttachedToMap();
            }
        ));

        tasks.Add((
            "Finalizing chunk loading",
            () => ChunkSerializer.PrintLoadDiagnostics()));

        return tasks;
    }
    public static (StaticMap Map, IEnumerable<(string Label, Action Action)> Tasks) LoadNew(StaticWorld world, Vector2 coords, SaveTag mapTag)
    {
        var map = new StaticMap(world, coords)
        {
            Name = (string)mapTag["Name"].Value,
            Coordinates = new Vector2((int)mapTag["X"].Value, (int)mapTag["Y"].Value)
        };

        mapTag.TryGetTagValue<string>(
            "Size",
            txt => map.Size = MapSize.AllSizes.First(f => f.Name == txt));

        var tasks = new List<(string Label, Action Action)>();

        if (mapTag.TryGetTag("Chunks", out var chunksTag))
            tasks.AddRange(map.LoadChunksNew(chunksTag));

        tasks.Add((
            "Loading town",
            () => mapTag.TryGetTag("Town", tag => map.Town.Load(tag))));

        tasks.Add((
            "Loading undiscovered areas",
            () => mapTag.TryGetTag("UndiscoveredAreas", map.UndiscoveredAreaManager.Load)));

        tasks.Add((
            "Loading random chunk indices",
            () => mapTag.TryGetTag(
                "_RandomOrderedChunkIndices",
                t => map._randomOrderedChunkIndices = [.. new List<int>().Load(t)])));

        return (map, tasks);
    }
    public static StaticMap Load(StaticWorld world, Vector2 coords, SaveTag mapTag)
    {
        var map = new StaticMap(world, coords)
        {
            Name = (string)mapTag["Name"].Value,
            Coordinates = new Vector2((int)mapTag["X"].Value, (int)mapTag["Y"].Value)
        };

        mapTag.TryGetTagValue<string>("Size", txt => map.Size = MapSize.AllSizes.First(f => f.Name == txt));

        mapTag.TryGetTag("Chunks", map.LoadChunks);
        mapTag.TryGetTag("Town", tag => map.Town.Load(tag)); // LOAD TOWN AFTER CHUNKS because references are resolved pertaining to the map

        mapTag.TryGetTag("UndiscoveredAreas", map.UndiscoveredAreaManager.Load);
        mapTag.TryGetTag("_RandomOrderedChunkIndices", t => map._randomOrderedChunkIndices = [.. new List<int>().Load(t)]);

        return map;
    }
    internal IEnumerable<(string Label, Action Action)> GetInitializationTasks()
    {
        yield return ("Initializing regions", this.Regions.Init);
        yield return ("Initializing undiscovered areas", this.InitUndiscoveredAreas);

        foreach (var task in this.GetReconstructionTasks())
            yield return task;
    }

    internal IEnumerable<(string Label, Action Action)> GetReconstructionTasks()
    {
        yield return ("Initializing map", this.Init);

        foreach (var task in this.GetResolveReferenceTasks())
            yield return task;
    }

    internal override IEnumerable<(string Label, Action Action)> GetResolveReferenceTasks()
    {
        var world = (StaticWorld)this.World;
        foreach (var task in world.GetResolveReferenceTasks())
            yield return task;
        //this.World.ResolveReferences();

        foreach (var task in this.Town.GetResolveReferenceTasks())
            yield return task;
        //this.Town.ResolveReferences();

        foreach (var comp in this.Comps)
            foreach (var task in comp.GetResolveReferenceTasks())
                yield return task;

        //yield return ("Initializing Map Comps", () =>
        //{
        //    foreach (var comp in this.Comps)
        //        foreach (var (_, task) in comp.GetResolveReferenceTasks())
        //            task.Invoke();
        //}
        //);
        //    comp.ResolveReferences();
        yield return ("Reconstructing Chunks", () =>
        {
            foreach (var chunk in this.ActiveChunks.Values)
                chunk.ResolveReferences();
        }
        );
        //foreach (var chunk in this.ActiveChunks.Values)
        //{
        //    chunk.ResolveReferences();
        //}

        yield return ("Scanning Block Entities", () =>
        {
            foreach (var be in this.BlockEntities)
            {
                foreach (var comp in this.Comps)
                    comp.Scan(be);
                this.Town.Scan(be);
            }
        }
        );
        //foreach (var be in this.BlockEntities)
        //{
        //    foreach (var comp in this.Comps)
        //        comp.Scan(be);
        //    this.Town.Scan(be);
        //}

        //foreach (var entity in this.Entities)
        //{
        //    foreach (var comp in this.Comps)
        //        comp.Scan(entity);
        //    this.Town.Scan(entity);
        //}
        yield return ("Scanning Entities", () =>
        {
            foreach (var entity in this.Entities)
            {
                foreach (var comp in this.Comps)
                    comp.Scan(entity);
                this.Town.Scan(entity);
            }
        }
        );
        yield return ("Scanning Cells", () =>
        {
            //foreach (var index in this.GetAllCellsWithIndex())
            //{
            //    this.Town.Scan(index);
            //}
            foreach (var chunk in this.ActiveChunks.Values)
                this.Town.Scan(chunk);
        }
        );
        //foreach (var index in this.GetAllCellsWithIndex())
        //{
        //    this.Town.Scan(index);
        //}
    }
    public override void LoadThumbnails()
    {
        this.LoadThumbnails(this.GetFullPath());
    }
    public void LoadThumbnails(string folderPath)
    {
        throw new UnreachableException();
        //var thumbFiles = new List<FileInfo>();

        //int i = 0;
        //foreach (FileInfo thumbFile in thumbFiles)
        //{
        //    using FileStream stream = new(thumbFile.FullName, FileMode.Open);
        //    Texture2D tex = Texture2D.FromStream(Game1.Instance.GraphicsDevice, stream);
        //    this.Thumbnails[i] = tex;
        //    this.Thumb.Sprites[i++] = new Sprite(tex, new Rectangle[][] { new Rectangle[] { tex.Bounds } }, tex.Bounds.Center.ToVector());
        //}
    }

    public bool InitChunks(Action<string, float> callback = null)
    {
        callback?.Invoke("Post processing chunks", 0);
        var sw = Stopwatch.StartNew();

        this.ResetChunkEdges();
        $"chunk edges reset in {sw.ElapsedMilliseconds} ms".ToConsole();

        this.Regions.Init();
        callback?.Invoke("Cacheing objects", 0);
        return true;
    }

    internal void ResetChunkEdges()
    {
        foreach (var ch in this.ActiveChunks.Values)
        {
            /// i'm calculating light at the end of map generation
            foreach (var vector in ch.MapCoords.GetNeighbors())
            {
                if (this.ActiveChunks.TryGetValue(GetChunkKey(vector), out var neighbor))
                    neighbor.InvalidateEdges();
            }
        }
    }
    public override Texture2D GetThumbnail()
    {
        GraphicsDevice gd = Game1.Instance.GraphicsDevice;
        float zoom = 1 / 8f;
        int width = (int)(this.Size.Blocks * Block.Width * zoom);
        Vector2 mapCoords = this.Global;
        //var renderer = new Renderer(width, width, x: mapCoords.X, y: mapCoords.Y, z: MaxHeight / 2, zoom: zoom);
        var final = new RenderTarget2D(gd, width, width);
        var camera = new Camera();
        var viewport = new MapView(width, width, this, camera);//, renderer);
        throw new Exception();
        //renderer.NewDraw(final, viewport, gd, EngineArgs.Default, new SceneState(), ToolManager.Instance);
        gd.SetRenderTarget(null);
        return final;
    }
    public static StaticMap Create(StaticWorld world, Vector2 coords)
    {
        throw new NotImplementedException();
        //var map = new StaticMap(world, coords);
        //world.Maps[coords] = map;
        //return map;
    }
 

    public override IEnumerable<Entity> GetObjects(IntVec3 min, IntVec3 max)
    {
        foreach (var cell in IntVec3Helper.GetBox(min, max))
        {
            foreach (var e in this.GetEntitiesAt(cell))
                yield return e;
        }
    }
    public override IEnumerable<Entity> GetObjects(BoundingBox box)
    {
        foreach(var cell in IntVec3Helper.GetBox(box.Min, box.Max))
        {
            foreach (var e in this.GetEntitiesAt(cell))
                yield return e;
        }
    }
    public override void WriteData(IDataWriter w)
    {
        w.Write(this.ID);
        w.Write(this.Name);
        w.Write(this.Coordinates.X);
        w.Write(this.Coordinates.Y);
        w.Write(this.Size.Name);
        this.Town.Write(w);
        this.UndiscoveredAreaManager.Write(w);
    }

    public static StaticMap ReadData(NetEndpoint net, IDataReader r)
    {
        var id = r.ReadMapId();

        var name = r.ReadString();
        var map = new StaticMap(net.World as StaticWorld, name)
        {
            Coordinates = new Vector2(r.ReadSingle(), r.ReadSingle()),
            ID = id
        };
        var size = r.ReadString();
        map.Size = MapSize.AllSizes.First(foo => foo.Name == size);
        map.Town.Read(r);
        map.UndiscoveredAreaManager.Read(r);
        return map;
    }
    
    public override bool SetBlockLuminance(IntVec3 global, byte luminance)
    {
        if (!this.TryGetAllInt(global, out var chunk, out int cell))
            return false;

        if (chunk.GetLuminance(cell) == luminance)
            return true;

        chunk.SetLuminance(cell, luminance);
        this.InvalidateCell(global);
        return true;
    }
    
    public override void InvalidateCell(IntVec3 global)
    {
        //if (!this.TryGetAll(global, out Chunk chunk, out Cell cell))
        if (!this.TryGetChunk(global, out var chunk))
            return;
        chunk.InvalidateCellAndLight(global);
    }

    public override void DrawWorld(MySpriteBatch mySB, MapView viewport)
    {
    }
    public override void DrawBeforeWorld(MySpriteBatch mySB, RenderContext ctx)
    {
        this.Town.DrawBeforeWorld(mySB, ctx);
    }

    public override bool IsInBounds(IntVec3 global)
    {
        //var maxz = this.GetMaxHeight();
        var maxside = this.Size.Blocks;
        return
            global.X >= 0 && global.X < maxside &&
            global.Y >= 0 && global.Y < maxside &&
            global.Z >= 0 && global.Z < MaxHeight;
    }
    
    public override void UpdateLight(IEnumerable<IntVec3> positions)
    {
        //this.LightingEngine.HandleImmediate(positions);
        this.LightingEngine.HandleImmediate(positions.Select(this.QueryPosition));
        //this.LightingEngine.HandleImmediate(positions);
    }
    #region IMap implementation

    //public override bool TryGetAll(int gx, int gy, int gz, out Chunk chunk, out Cell cell, out int lx, out int ly)
    //{
    //    if (gz > MaxHeight - 1 || gz < 0)
    //    {
    //        lx = 0;
    //        ly = 0;
    //        chunk = null;
    //        cell = null;
    //        return false;
    //    }
    //    if (this.TryGetChunk(gx, gy, out chunk))
    //    {
    //        lx = gx - (int)chunk.Start.X;
    //        ly = gy - (int)chunk.Start.Y;
    //        cell = chunk[Chunk.GetCellIndex(lx, ly, gz)];
    //        return true;
    //    }
    //    lx = 0;
    //    ly = 0;
    //    chunk = null;
    //    cell = null;
    //    return false;
    //}
    public override Vector2 GetOffset()
    {
        return this.Global;
    }
    public override string GetName()
    {
        return this.Name;
    }
    public override Dictionary<int, Chunk> GetActiveChunks()
    {
        return this.ActiveChunks;
    }
    public override void SetSkyLight(IntVec3 global, byte value)
    {
        var ch = this.GetChunk(global);
        var loc = global.ToLocal();
        ch.SetSkylight(loc, value);
        ch.InvalidateLight(global);
        foreach (var n in global.GetNeighbors())
        {
            if (this.TryGetChunk(n, out Chunk nchunk))
            {
                nchunk.InvalidateLight(n);
            }
        }
        return;
    }
    public override void SetBlockLight(IntVec3 global, byte value)
    {
        var ch = this.GetChunk(global);
        if (ch is null)
        {
            return;
        }

        var loc = global.ToLocal();
        ch.SetBlockLight(loc, value);
        ch.InvalidateLight(global);
        foreach (var n in global.GetNeighbors())
        {
            if (this.TryGetChunk(n, out Chunk nchunk))
            {
                nchunk.InvalidateLight(n);
            }
        }
        return;
    }

    //public override byte GetSkyDarkness()
    //    => this.SkyDarkness;
    
    public override byte GetSunLight(IntVec3 global)
    {
        Chunk.TryGetSunlight(this, global, out byte sunlight);
        return sunlight;
    }

    public override List<Entity> GetEntitiesAroundChunk(Vector3 global)
    {
        var chunks = this.GetChunks(global.GetChunkCoords(), 1);
        var entities = new List<Entity>();
        foreach (var ch in chunks)
            entities.AddRange(ch.Entities);
        return entities;
    }
    public override int GetSizeInChunks()
    {
        return this.Size.Chunks;
    }

    public override int GetMaxHeight()
    {
        return MaxHeight;
    }

    static readonly Color ColorMidnight = new(21, 27, 84);
    static readonly Color ColorMango = new(255, 128, 64);
    static readonly Color ColorBronze = new(205, 127, 50);

    static readonly Dictionary<float, Color> AmbientColors = new() { { 0, Color.White }, { 0.5f, Color.Red }, { 1f, Color.Blue } };
    Color CachedAmbientColor;

    /// <summary>
    /// TODO: move ambient color to biome class
    /// </summary>
    /// <returns></returns>
    public override Color GetAmbientColor()
    {
        return this.CachedAmbientColor;
    }
    void CalculateAmbientColor()
    {
        var col = this.UpdateAmbientColor();
        this.CachedAmbientColor = col;
        this.Ambient = col.ToVector4();
        this.RebuildAmbientLut();
    }
    public void RebuildAmbientLut()
    {
        for (int i = 0; i < 16; i++)
        {
            var col = this.Ambient * LightLutFloat[i];
            col.W = 1f;
            _ambientLightLut[i] = col;
        }
    }
    private Color UpdateAmbientColor()
    {
        var nightAmount = 1 - this.Sunlight;// (float)this.GetDayTimeNormal();
        for (int i = 0; i < AmbientColors.Count - 2; i++)
        {
            var a = AmbientColors.ElementAt(i);
            var b = AmbientColors.ElementAt(i + 1);
            var c = AmbientColors.ElementAt(i + 2);

            if (a.Key <= nightAmount && nightAmount < c.Key)
            {
                var t = (nightAmount - a.Key) / (c.Key - a.Key);
                var ab = Color.Lerp(a.Value, b.Value, t);
                var bc = Color.Lerp(b.Value, c.Value, t);
                return Color.Lerp(ab, bc, t);
            }
            else if (nightAmount == c.Key)
                return c.Value;
        }

        return Color.Lime;
    }
    public override void SetAmbientColor(Color color)
    {
        this.AmbientColor = color;
    }
    public override MapThumb GetThumb()
    {
        return this.Thumb;
    }
    public const int Zenith = 14; // start with daylight
    //public const int Zenith = 0; // start with nightlight
    public static readonly ulong DayTimeOffset =
        (ulong)(Ticks.PerGameDay - Ticks.FromHours(Zenith - 12));

    public override double GetDayTimeNormal()
    {
        ulong ticksPerDay = (ulong)Ticks.PerGameDay;
        ulong ticksToday = (this.World.CurrentTick.Value + DayTimeOffset) % ticksPerDay;

        double normal = (double)ticksToday / ticksPerDay;
        double angle = normal * 2 * Math.PI;

        double daylight = Math.Clamp((1 + 3 * Math.Cos(angle)) / 2, 0, 1);

        return 1 - daylight;
    }

    //public override double GetDayTimeNormal()
    //{
    //    //double normal = (this.Clock.TotalMinutes - Ticks.PerGameMinute * (Zenith - 12)) / Ticks.IngameMillisecondsPerTick;// 1440f;


    //    double normal = (this.World.Clock.TotalMinutes - Ticks.PerSecond * (Zenith - 12)) / 1440f;
    //    //double normal = (this.Clock.TotalMinutes / Ticks.IngameMillisecondsPerTick - (Zenith - 12));// 1440f;
    //    double nn = normal * 2 * Math.PI;
    //    nn = 3 * Math.Cos(nn);
    //    return Math.Max(0, Math.Min(1, (1 + nn) / 2f));
    //}
    #endregion
    /// <summary>
    /// Called after terrain has been generated. Detects cells at the edges of 'caves' and enqueues them to receive light from their adjacent cells that are open to sunlight 
    /// </summary>
    //private void InitializeLight()
    //{
    //    var queued = new HashSet<IntVec3>();
    //    for (int i = 0; i < Size.Blocks; i++)
    //    {
    //        for (int j = 0; j < Size.Blocks; j++)
    //        {
    //            var h = this.GetHeightmapValue(i, j);
    //            for (int k = 0; k < h; k++)
    //            {
    //                var pos = new IntVec3(i, j, k);
    //                if (pos.GetAdjacentHorLazy().Any(n => this.GetCell(n) is Cell cell && this.GetHeightmapValue(n.X, n.Y) < k && !queued.Contains(n)))
    //                    queued.Add(pos);
    //            }
    //        }
    //    }
    //    this.UpdateLight(queued);
    //}
    internal void InitializeLight()
    {
        var sw = Stopwatch.StartNew();

        var seeds = new List<IntVec3>(Size.Blocks * Size.Blocks);

        for (int i = 0; i < Size.Blocks; i++)
        {
            for (int j = 0; j < Size.Blocks; j++)
            {
                var h = this.GetHeightmapValue(i, j);
                seeds.Add(new IntVec3(i, j, h + 1));
            }
        }

        sw.Stop();
        $"light seeds: {seeds.Count} collected in {sw.ElapsedMilliseconds}ms".ToConsole();

        sw.Restart();

        this.LightingEngineBucket.InitializeSkylight(seeds);

        sw.Stop();
        $"bucket light updated in {sw.ElapsedMilliseconds}ms".ToConsole();
    }
    
    internal void InitUndiscoveredAreas()
    {
        //callback?.Invoke("Detecing undiscovered areas", 0);
        this.UndiscoveredAreaManager.Init(); // TODO: send undiscovered areas to clients instead of them initializing them themselves?
    }
    public static Stopwatch swIsUndiscovered = new();

    internal override bool IsUndiscovered(IntVec3 global)
    {
        swIsUndiscovered.Start();
        //this.TryGetAll(global, out _, out var cell, out CellId _);
        //if (cell.Discovered)
        if(this.GetCellDiscovered(global))
        {
            swIsUndiscovered.Stop();
            return false;
        }

        foreach (var offset in IntVec3.AdjacentIntVec3)
        {
            var n = global + offset;
            if (
                this.TryGetAllInt(n.X, n.Y, n.Z, out var nChunk, out int index) &&
                //nCell.Block == BlockDefOf.Air.Block &&
                nChunk.GetBlockDef(index) == BlockDefOf.Air &&
                //nCell.Discovered)
                //this.GetCellDiscovered(n))
                nChunk.GetDiscovered(index))
            {
                swIsUndiscovered.Stop();
                return false;
            }
        }
        swIsUndiscovered.Stop();
        return true;
    }
    internal override void AreaDiscovered(HashSet<Vector3> hashSet)
    {
        foreach (var global in hashSet)
        {
            var chunk = this.GetChunk(global);
            chunk.InvalidateMesh();
        }
        this.Net.Report("Area discovered!");
    }
    //internal override void CameraRecenter()
    //{
    //    var x = this.Size.Blocks / 2;
    //    var y = x;
    //    var z = this.GetHeightmapValue(x, y);
    //    this.Camera.CenterOn(new Vector3(x, y, z), true);
    //}
    internal void SpawnStartingActors(Actor[] actors)
    {
        var x = this.Size.Blocks / 2;
        var y = x;
        var z = this.GetHeightmapValue(x, y);
        var center = new IntVec3(x, y, z);
        var radial = center.GetRadial(Chunk.Size).GetEnumerator();
        for (int i = 0; i < actors.Length; i++)
        {
            var actor = actors[i];
            IntVec3 current;
            do
            {
                radial.MoveNext();
                current = radial.Current;
            } while (!this.IsStandableIn(current));
            actor.Global = current;
            //this.World.Register(actor);
            //EntitySystem.Register(actor, this.World);
            EntitySystem.Spawn(actor, this, actor.Global, Vector3.Zero);
            //this.Spawn(actor, actor.Global, Vector3.Zero);
        }
    }

    int Index(int x, int y, int z)
    {
        var index = (z * this.Size.Blocks + y) * this.Size.Blocks + x;
        return index;
    }

    int Index(IntVec3 v) => this.Index(v.X, v.Y, v.Z);

    public override IEnumerable<Control> GetTooltipControls()
    {
        yield return this.ToString().ToLabel();
    }
}
