using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Systems.Factions;
using Project1.Core.Systems.Lifecycle;
using Project1.Core.Systems.Pathing;
using Project1.Core.Systems.WorldGen;
using Project1.Core.UI;
using Project1.Core.UI.Hud;
using Project1.Core.World;
using Project1.Core.World.Actions;
using Project1.Core.World.Frontiers;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Project1.Core.Simulation;

public class StaticWorld : WorldBase
{
    public const int Zenith = 14;

    static readonly string[] NameFirst = {"glory", "thunder", "realm", "world", "city", "town", "far", "outer", "rim", "border",
        "land", "ville", "honor", "elder", "rock", "stone", "wood", "gold", "silver", "iron", "vale", "spring", "lake",
        "high", "view", "mount", "valor", "thorn"};

    static readonly string WorldsPath = GlobalVars.SaveDir + "/Worlds/Static/";

    TimeSpan ClockOffset = TimeSpan.FromHours(12);

    ulong currentTick;

    internal readonly PopulationManager PopulationManager;

    internal readonly WorldComp_Actions Actions;

    internal readonly WorldComp_Factions Factions;

    internal readonly WorldComp_Pathing Pathing;

    internal readonly FrontierManager Frontiers;

    internal readonly WorldComp_LifeCycle LifeCycle;

    public bool Flat;

    public bool Lighting;

    public IWorldSpaceManager Space;

    public bool Trees;

    StaticWorld() : base()
    {
        this.MaxHeight = 128;
        this.DefaultBlock = BlockDefOf.Soil.Block;
        this.Terraformers = [];
        this.Trees = true;
        this.PopulationManager = new PopulationManager(this);
        this.Ownership = new(this);
        this.Factions = new(this);
        this.Actions = new(this);
        this.LifeCycle = new(this);
        this.Space = new FrontierManager(this);
        this.Frontiers = (FrontierManager)this.Space;
        this.Pathing = new(this);

        this.Comps.AddRange(
            this.Space as FrontierManager,
            this.Ownership,
            this.Factions,
            this.Actions,
            this.LifeCycle,
            this.Pathing
            );
    }

    public StaticWorld(
        SaveTag save,
        List<(string Label, Action Action)> loadingTasks)
        : this()
    {
        // Load the world-level data first. This includes the entity registry,
        // which must be populated before chunks are deserialized.
        base.Load(save);

        this.Name = (string)save["Name"].Value;
        this.Seed = (int)save["Seed"].Value;

        save.TryGetTagValue<int>("RandomState", v =>
        {
            this.Random = new Random(v);
        });

        if (save.TryGetTag("Flat", out SaveTag flatTag))
            this.Flat = (bool)flatTag.Value;

        save.TryGetTagValue<ulong>("CurrentTick", v =>
        {
            this.CurrentTick = (ulong)v;
        });

        if (save.TryLoadDef<BlockDef>("DefaultBlock", out var bd))
            this.DefaultBlock = bd.Block;
        else
            this.DefaultBlock = BlockDefOf.Soil.Block;

        this.Terraformers = [.. Terraformer.Defaults.Select(d => d.Create())];

        this.Population.TryLoad(save, "Population");

        var mapsList = save["Maps"].Value as List<SaveTag>;

        foreach (var tag in mapsList)
        {
            var (map, tasks) = StaticMap.LoadNew(this, Vector2.Zero, tag);

            loadingTasks.AddRange(tasks);

            loadingTasks.Add((
                $"Registering map {map.Name}",
                () => this.AddMap(map)));

            loadingTasks.AddRange(map.GetInitializationTasks());
        }
    }

    public StaticWorld(SaveTag save)
        : this()
    {
        base.Load(save);

        this.Name = (string)save["Name"].Value;
        this.Seed = (int)save["Seed"].Value;
        save.TryGetTagValue<int>("RandomState", v =>
        {
            this.Random = new Random(v);
        });
        if (save.TryGetTag("Flat", out SaveTag flatTag))
            this.Flat = (bool)flatTag.Value;
        save.TryGetTagValue<ulong>("CurrentTick", v => this.CurrentTick = (ulong)v);

        if (save.TryLoadDef<BlockDef>("DefaultBlock", out var bd))
            this.DefaultBlock = bd.Block;
        else
            this.DefaultBlock = BlockDefOf.Soil.Block;
        this.Name = (string)save["Name"].Value;

        this.Terraformers = [.. Terraformer.Defaults.Select(d => d.Create())]; // HACK

        this.Population.TryLoad(save, "Population");
        var mapsList = save["Maps"].Value as List<SaveTag>;
        var sw = Stopwatch.StartNew();

        foreach (var tag in mapsList)
        {
            var map = StaticMap.Load(this, Vector2.Zero, tag);
            this.AddMap(map);
        }

        sw.Stop();
        Debug.WriteLine($"[LOAD] Map loading: {sw.Elapsed.TotalMilliseconds:F2} ms");
        //foreach (var tag in mapsList)
        //{
        //    var map = StaticMap.Load(this, Vector2.Zero, tag);
        //    this.AddMap(map);
        //}

    }
    public StaticWorld(IDataReader r)
       : this()
    {
        base.Read(r);
        this.Name = r.ReadString();
        this.Seed = r.ReadInt32();
        this.CurrentTick = r.ReadUInt64();
        this.Trees = r.ReadBoolean();
        this.DefaultBlock = r.ReadDef<BlockDef>().Block;
        this.Terraformers.ReadListAbstract(r);
        this.Population.Read(r);
    }
    public StaticWorld(string name, List<Terraformer> mutators)
       : this()
    {

        if (name.IsNullEmptyOrWhiteSpace())
            throw new ArgumentNullException();
        this.Name = name;
        this.SeedArray = GetHash(name);
        this.Seed = BitConverter.ToInt32(this.SeedArray, 0);
        this.Random = new Random(this.Seed);
        this.Terraformers = mutators;
        this.DefaultBlock = BlockDefOf.Soil.Block;
    }


    GroupBox CreateUI()
    {
        var box = new GroupBox();
        var winPop = new Lazy<Window>(() => new Window(this.PopulationManager.Gui) { Title = "Population", Movable = true, Closable = true });
        var btnPop = new ButtonFinal("Population").SetLeftClickAction(b => winPop.Value.Toggle());
        box.AddControls(btnPop);

        foreach (var p in this.Comps.Select(c => c.GetGui()).Where(p => p.HasValue))
        {
            var win = new Lazy<Window>(() => new Window(p.Value.control) { Title = p.Value.label, Movable = true, Closable = true });
            var btn = new ButtonFinal(p.Value.label).SetLeftClickAction(b => win.Value.Toggle());
            box.AddControlsBottomLeft(btn);
        }
        return box;
    }

    internal FrontierDef PlaceAtRandom(Actor actor)
    {
        return this.Space.PlaceAtRandom(actor);
    }

    internal SaveTag SaveToTag()
    {
        var tag = base.Save();
        tag.Add(new SaveTag(SaveTag.Types.Int, "Seed", this.Seed));
        var currentRandomState = this.Random.Next();
        this.Random = new Random(currentRandomState);
        tag.Add(new SaveTag(SaveTag.Types.Int, "RandomState", currentRandomState));
        tag.Save("CurrentTick", this.currentTick);
        tag.SaveDef("DefaultBlock", this.DefaultBlock.BlockDef);
        this.Name.Save(tag, "Name");
        this.Population.Save(tag, "Population");
        this.Terraformers.SaveAbstract(tag, "Mutators");
        var mapsTag = new SaveTag(SaveTag.Types.List, "Maps", SaveTag.Types.Compound);
        foreach (var map in this.Maps)
            mapsTag.Add(map.Save());
        tag.Add(mapsTag);
        return tag;
    }

    public override bool DisposeEntity(EntityRefId netId)
    {
        if (!base.DisposeEntity(netId))
            return false;
        this.Events.Post(new EntityDisposedNewEvent(this, netId));
        return true;
    }

    public override void Draw(SpriteBatch sb, Camera cam)
    {
        foreach (var map in this.Maps)
        {
            map.GetThumb().Draw(sb, cam);
        }
    }

    public DirectoryInfo GetDirectory()
    {
        return new DirectoryInfo(GlobalVars.SaveDir + @"\Worlds\Static\" + this.Name + @"\");
    }

    public override Faction GetFaction(FactionId id)
        => this.FactionRegistry[id];
    public void GetFileInfo(out string saveDir, out string worldDir, out string worldFile)
    {
        saveDir = GlobalVars.SaveDir + @"/Worlds/";
        worldDir = this.Name + @"/";
        worldFile = this.Name + ".world.sat";
    }
    public override FrontierDef GetFrontierOf(Entity entity)
    {
        return this.Space.GetFrontier(entity)?.Def;
    }

    public static byte[] GetHash(string inputString)
    {
        using HashAlgorithm algorithm = SHA256.Create();
        return algorithm.ComputeHash(Encoding.UTF8.GetBytes(inputString));
    }

    public static string GetLastWorldName()
    {
        return (string)Engine.Config.Descendants("LastWorld").FirstOrDefault();
    }
    public string GetName()
    {
        return this.Name;
    }

    public string GetPath()
    {
        return WorldsPath + this.Name + "/";
    }

    public Random GetRandom()
    {
        return this.Random;
    }
    public static string GetRandomName()
    {
        var rand = new Random();
        var name = NameFirst.SelectRandom(rand) + NameFirst.SelectRandom(rand);
        return name.First().ToString().ToUpper() + name[1..];
    }

    public int GetSeed()
    {
        return this.Seed;
    }
    public static DirectoryInfo[] GetWorlds()
    {
        DirectoryInfo directory = new DirectoryInfo(WorldsPath);
        if (!Directory.Exists(directory.FullName))
            Directory.CreateDirectory(directory.FullName);
        return directory.GetDirectories();
    }
    public override void OnHudCreated(Hud hud)
    {
        var win = new Window(this.CreateUI()) { Movable = true, Closable = true };
        win.AutoSize = true;
        hud.AddButton(new IconButton()
        {
            HoverFunc = () => "World",
            LeftClickAction = () =>
            {
                win.Toggle();
            },
        });
        this.Map.OnHudCreated(hud);
    }

    public override void OnTargetSelected(IUISelection info, ISelectable selected)
    {
        this.PopulationManager.OnTargetSelected(info, selected);
    }
    public override void OnTargetSelected(SelectionManager info, ISelectable selected)
    {
        this.PopulationManager.OnTargetSelected(info, selected);
    }
    public override void PlaceAt(Entity entity, WorldSpacePosition pos)
    {
        this.Space.PlaceAt(entity, pos);
    }

    public override void ResolveReferences()
    {
        this.Population.ResolveReferences();
        foreach (var comp in this.Comps)
            comp.EnsureInitialized();
        foreach (var entity in this.Entities)
            foreach (var comp in this.Comps)
                comp.Scan(entity);
    }
    internal IEnumerable<(string Label, Action Action)> GetResolveReferenceTasks()
    {
        yield return ("Initializing World", this.ResolveReferences);
    }
    public override void Tick()
    {
        this.PopulationManager.Tick();
        foreach (var comp in this.Comps)
            comp.Tick();
        this.CurrentTick++;
    }
    public override void WriteData(IDataWriter w)
    {
        base.Write(w);
        w.Write(this.Name);
        w.Write(this.Seed);
        w.Write(this.CurrentTick);
        w.Write(this.Trees);
        w.Write(this.DefaultBlock.BlockDef);
        this.Terraformers.WriteAbstract(w);
        this.Population.Write(w);
    }

    public override TimeSpan Clock => this.ClockOffset + TimeSpan.FromMilliseconds((double)this.CurrentTick * Ticks.IngameMillisecondsPerTick);
    public override SimulationTick CurrentTick { get => this.currentTick; set => this.currentTick = value; }
    public override float Gravity => -0.015f;//-0.04f;// -0.05f; //35f;

    public StaticMap Map => this.Maps.First() as StaticMap;
    public override PopulationManager Population => this.PopulationManager;
}

internal record struct WorldLoadedEvent(StaticWorld World) : IWorldEvent;
