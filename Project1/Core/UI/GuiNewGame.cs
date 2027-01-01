using Microsoft.Xna.Framework;
using Project1.Core.Entities.Actors;
using Project1.Core.Networking;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.WorldGen;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.UI;

class GuiNewGame : GroupBox
{
    public GuiNewGame(Action cancelAction)
    {
        var tab_World = new GroupBox();
        //var label_mapsize = new Label("Map size");

        var guiname = TextBox.CreateWithLabel("Name", StaticWorld.GetRandomName(), 150, out _, out var txtboxname);
        txtboxname.InputFilter = char.IsLetterOrDigit;

        var btn_randomName = new IconButton()
        {
            HoverText = "Randomize",
            BackgroundTexture = UIManager.Icon16Background,
            Name = "Randomize",
            Icon = new Icon(UIManager.Icons16x16, 1, 16),
            LeftClickAction = () => txtboxname.Text = StaticWorld.GetRandomName()
        };
        guiname.AddControlsTopRight(btn_randomName);
        var defaultSizes = MapBase.MapSize.AllSizes;
        var selectedSize = defaultSizes.First();
        var comboSize = new ComboBoxNewNew<MapBase.MapSize>(defaultSizes, guiname.Width, "Size", s => s.Name, () => selectedSize, s => selectedSize = s);

        Window winTerraformers = null;
        var terraformers = Terraformer.Defaults.Select(d => d.Create()).ToList();
        var btnbox = new GroupBox().AddControlsHorizontally(
           new ButtonFinal("Apply", apply),
           new ButtonFinal("Cancel", cancel),
           new ButtonFinal("Defaults", defaults));
        var terraformersTable = Terraformer.GuiTable;
        terraformersTable.AddItems(terraformers.SelectMany(t => t.GetAdjustableParameters()));
        //winTerraformers = terraformers.Select(t => t.GetUI()).ToGroupBoxVertically().AddControlsBottomLeft(btnbox).ToPanel().ToWindow("Terraformers Properties", closable: false, movable: false);
        winTerraformers = new GroupBox()// { BackgroundColor = Color.Lime * .5f, Padding = 10 }
            .AddControlsVertically(0, Alignment.Horizontal.Center,
                terraformersTable.ToPanel(),//.ToPanel(BackgroundStyle.TickBox, opacity: .5f), 
                //new GroupBox() { BackgroundColor = Color.Black * .5f, Padding = 5 }.AddControls(btnbox))//.ToPanel(BackgroundStyle.TickBox, opacity: .5f))
                btnbox.ToPanel())//BackgroundStyle.TickBox, opacity: .5f))
            .ToWindow("Terraformers Properties", closable: false, movable: false);

        var btnadvanced = new ButtonFinal("Advanced", toggleAdvanced, guiname.Width);

        tab_World.AddControlsVertically(1,
            guiname,
            comboSize,
            btnadvanced);

        var btn_create = new ButtonFinal("Create", openActorCreationGui);
        var btn_cancel = new ButtonFinal("Cancel", cancelAction);

        this.AddControlsVertically(0, Alignment.Horizontal.Right,
            tab_World.ToPanel(),
            UIHelper.Wrap(btn_create, btn_cancel)
            );

        void openActorCreationGui()
        {
            var actorsCreateBox = new GroupBox();
            var actors = new List<Actor>();
            var actorsui = new GuiActorCreation(actors);
            var btnstart = new ButtonFinal("Start", () =>
            {
                this.CreateMap(txtboxname.Text, selectedSize, terraformers, actors.ToArray());
                actorsCreateBox.TopLevelControl.Hide();
            });
            var btnback = new ButtonFinal("Back", () => { actorsui.GetWindow().Hide(); this.GetWindow().Show(); });
            actorsCreateBox.AddControlsVertically(0, Alignment.Horizontal.Right,
                actorsui,
                UIHelper.Wrap(btnstart, btnback)
                );
            var createActorsWindow = new Window(actorsCreateBox) { Closable = false, Movable = false };
            createActorsWindow.LocationFunc = () => UIManager.Center;
            createActorsWindow.Anchor = Vector2.One * .5f;
            createActorsWindow.Show();
            this.GetWindow().Hide();
        }

        void toggleAdvanced() 
        {
            winTerraformers.ToggleDialog();
        };

        void apply()
        {
            winTerraformers.Hide();
        }
        void cancel()
        {
            defaults();
            apply();
        }
        void defaults()
        {
            foreach (var t in terraformers)
                foreach(var p in t.GetAdjustableParameters())
                    p.ResetValue();
        }
    }

    void CreateMap(string name, StaticMap.MapSize size, List<Terraformer> terraformers, Actor[] actors)
    {
        StartGameNew(name, size, terraformers, actors);
    }
    void StartGameNew(string name, StaticMap.MapSize size, List<Terraformer> terraformers, Actor[] actors)
    {
        var world = new StaticWorld(name, terraformers);
        var map = new StaticMap(world, "test", Vector2.Zero, size);

        var loadingTasks = WorldGenerationSystem.GetGenerationTasks(world)
            .Concat(MapGenerationSystem.GetGenerationTasks(map))
            .ToList();

        var progress = new LoadingProgress();

        var loadingDialog = new DialogLoading("Please wait...", progress);
        loadingDialog.ShowDialog();

        Game1.Instance.LoadingTasks = new LoadingTaskRunner(
            loadingTasks,
            progress,
            () =>
            {
                loadingDialog.Close();
                OnMapGenerated(actors, world, map);
            });
    }
    //void StartGameNewOld(string name, StaticMap.MapSize size, List<Terraformer> terraformers, Actor[] actors)
    //{
    //    var loadingDialog = new DialogLoading();
    //    loadingDialog.ShowDialog();
    //    var world = new StaticWorld(name, terraformers);

    //    var map = new StaticMap(world, "test", Vector2.Zero, size);
    //    //var loadingTasks = world.GetGenerationTasks()
    //    //    .Concat(map.GetGenerationTasks())
    //    //    .ToList();
    //    var loadingTasks = WorldGenerationSystem.GetGenerationTasks(world).Concat(MapGenerationSystem
    //        .GetGenerationTasks(map))
    //        .ToList();

    //    var taskCount = loadingTasks.Count;
    //    var i = 0;

    //    Task.Factory.StartNew(() =>
    //    {
    //        foreach ((string label, Action action) in loadingTasks)
    //        {
    //            loadingDialog.Refresh(string.Format(label, i, taskCount), i / (float)taskCount);
    //            i++;
    //            action();
    //        }
    //    }).ContinueWith(_ => OnMapGenerated(actors, world, map));
    //    loadingDialog.Close();
    //}

    private static void OnMapGenerated(Actor[] actors, StaticWorld world, StaticMap map)
    {
        //world.AddMap(map);
        string localHost = "127.0.0.1";
        UIConnecting.Create(localHost);
        Server.Start();
        //Server.Instance.SetWorld(world);
        world.AddMap(map);

        foreach (var actor in actors)
            EntitySystem.Register(actor, world);
        foreach (var a in actors)
            map.Town.AddMember(a);
        map.SpawnStartingActors(actors);

        Server.Instance.SetWorld(world);
        Server.Instance.AddMap(map);
        Server.Instance.ViewMap(map.ID).SnapToMapCenter();
        Client.Instance.Connect(localHost, "host", a => LobbyWindow.Instance.Console.Write($"Connected to {localHost}")); 
        // TODO dont manipulate the gui in concurrent threads!!!!!
    }
}
