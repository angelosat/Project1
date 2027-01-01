using Microsoft.Xna.Framework;
using Project1.Core.AI;
using Project1.Core.Networking;
using Project1.Core.Networking.Packets;
using Project1.Core.Networking.Simulation;
using Project1.Core.Screens;
using Project1.Core.Serialization;
using Project1.Core.Simulation;
using Project1.Core.Towns;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Project1.Core;

sealed class GameModeStaticMaps : GameMode
{
    private const int ChunksPerTick = 3;
    static readonly string SavePath = GlobalVars.SaveDir + "/Worlds/";
    readonly CommandParserMap Parser = new();

    public GameModeStaticMaps()
    {
        this.Name = "Static Map";

        this.GameComponents.Add(new TownsManager());
        this.GameComponents.Add(new AIManager());
    }

    public override GameScreen GetWorldSelectScreen(INetEndpoint net)
    {
        throw new System.NotImplementedException();
    }
    public override bool IsPlayerWithinRangeForPacket(PlayerData player, Vector3 packetEventGlobal)
    {
        return true;
    }
    public override void OnIngameMenuCreated(IngameMenu menu)
    {
        var btn_save = new ButtonFinal("Save", width: menu.PanelButtons.ClientSize.Width) { LeftClickAction = IngameSave };
        menu.PanelButtons.Controls.Insert(0, btn_save);
        //menu.PanelButtons.Controls.AlignVertically();
        menu.PanelButtons.AlignVertically();
        menu.SizeToControl(menu.PanelButtons);
    }
    public override void ParseCommand(NetEndpoint net, string command)
    {
        this.Parser.Execute(net, command);
    }
    internal static FileInfo[] GetSaves()
    {
        DirectoryInfo directory = new DirectoryInfo(SavePath);
        if (!Directory.Exists(directory.FullName))
        {
            Directory.CreateDirectory(directory.FullName);
        }

        return directory.GetFiles().OrderByDescending(s => s.CreationTime).ToArray();
    }
    internal override void AllChunksReceived(NetEndpoint net, MapId mapid)
    {
        "all chunks loaded!".ToConsole();

        net.Events.Post(new ChunksLoadedEvent());

        var client = (Client)net;
        var map = client.PendingMaps[mapid] as StaticMap;
        client.PendingMaps.Remove(mapid);

        var loadingTasks = this.GetMapInitializationTasks(map).ToList();

        var progress = new LoadingProgress();
        var loadingDialog = new DialogLoading("Please wait...", progress);
        loadingDialog.ShowDialog();

        Game1.Instance.LoadingTasks = new LoadingTaskRunner(
            loadingTasks,
            progress,
            () =>
            {
                loadingDialog.Close();

                client.AddMap(map);
                client.ViewMap(map.ID).SnapToMapCenter();

                var ingame = Ingame.Instance.Initialize(client);
                ScreenManager.Add(ingame);
            });
    }
    //internal override void AllChunksReceived(NetEndpoint net, MapId mapid)
    //{
    //    // all chunks received, enter world
    //    "all chunks loaded!".ToConsole();
    //    net.Events.Post(new ChunksLoadedEvent());
    //    var client = net as Client;
    //    var map = client.PendingMaps[mapid] as StaticMap;
    //    client.PendingMaps.Remove(mapid);
    //    map.Regions.Init();
    //    map.InitUndiscoveredAreas();
    //    map.Init();
    //    map.ResolveReferences();
    //    client.AddMap(map);
    //    client.ViewMap(map.ID).SnapToMapCenter();

    //    var ingame = Ingame.Instance.Initialize(client);

    //    //map.CameraRecenter(); // TODO: save camera position
    //    ScreenManager.Add(ingame); // TODO: find out why there's a freeze when ingame screen begins (and causing rendertargets during ingame.initialize() not work
    //}
    internal override void ChunkReceived(Server server, int playerid, MapId mapid, IntVec2 chunkCoords)
    {
        var player = server.GetPlayer(playerid);
        var map = server.World.Get(mapid);
        var ch = map.ActiveChunks[MapBase.GetChunkKey(chunkCoords)];
        player.SentChunks.Remove((server.World.Get(mapid), ch));
        if (player.SentChunks.Count == 0 && player.PendingChunks.Count == 0)
            player.SendSnapshots = true;
    }
    internal override IEnumerable<(string label, Action action)> GetMapInitializationTasks(MapBase mapBase)
    {
        return ((StaticMap)mapBase).GetInitializationTasks();
    }
    //internal override IEnumerable<(string label, Action action)> GetClientInitTasks(MapBase mapBase)
    //{
    //    var map = (StaticMap)mapBase;
    //    yield return ("Initializing regions", () => map.Regions.Init());
    //    yield return ("Initializing undiscovered areas", () => map.InitUndiscoveredAreas());
    //    yield return ("Initializing map", () => map.Init());
    //    foreach (var task in map.GetResolveReferenceTasks())
    //        yield return task;
    //    //yield return ("Resolving references", () => map.ResolveReferences());
    //}
    internal override Control GetNewGameGui(Action cancelAction)
    {
        return new GuiNewGame(cancelAction);
    }
    internal override Control LoadGame()
    {
        return SaveFileManager.InitGui();
    }
    internal override void MapsReceived(Client client)
    {
        PacketChunkRequest.Send(client, client.PlayerData.ID);
    }
    internal override void OnMainMenuCreated(MainMenuWindow mainmenu) { }
    internal override void PlayerConnected(Server server, PlayerData player)
    {
        PacketWorld.Send(server, player);
        PacketMap.Send(server, player);
    }
    internal override void Update(Server server)
    {
        this.SendPendingChunks(server);
    }
    void IngameSave()
    {
        // TODO: store the map reference here? or pass something like a game state as an argument so i can select what to save?
        var map = Server.Instance.World.MainMap as StaticMap;
        DialogInput getSaveName = null;
        ScrollableBoxNewNew groupBox = null;
        var box = new GroupBox();
        var overwriteBtnWidth = ButtonFinal.GetWidth(UIManager.Font, "Overwrite");
        var table = new Table<FileInfo>();
        table
            .AddColumn("filename", 256, f => new Label(Path.GetFileNameWithoutExtension(f.Name)))
            .AddColumn("datetime", 160, f => new Label(f.CreationTime.ToString("R")))
            .AddColumn("overwrite", overwriteBtnWidth, f => new ButtonFinal("Overwrite") { LeftClickAction = () => saveNew(Path.GetFileNameWithoutExtension(f.Name)) }.ShowOnParentFocus(true))
            .AddColumn("delete", 16, f => IconButton.CreateCloseButton().SetLeftClickAction(b => SaveFile.Delete(f, () => table.RemoveItem(f))).ShowOnParentFocus(true))
            ;

        var saves = GetSaves();
        table.AddItems(saves);
        groupBox = ScrollableBoxNewNew.FromClientSize(table.RowWidth, table.GetHeightFromRowCount(16), ScrollModes.Vertical);
        groupBox.AddControls(table);
        var tablePanel = groupBox.ToPanel();

        getSaveName = new DialogInput("Enter save name", saveNew, 300, map.World.Name);

        box.AddControlsVertically(
            tablePanel,
            new ButtonFinal("Create new save file", tablePanel.Width) { LeftClickAction = delegate { getSaveName.ShowDialog(); } });

        box.ToWindow("Save", true, false).ShowDialog();

        void saveNew(string name = "")
        {
            var tag = new SaveTag(SaveTag.Types.Compound, "Save");
            var world = map.World as StaticWorld; // TODO: add methods to interface instead of casting them?

            name = name.IsNullEmptyOrWhiteSpace() ? world.Name : name;

            string directory = GlobalVars.SaveDir + @"/Worlds/";
            string worldPath = @"/Saves/Worlds/";
            string fullPath = worldPath + name + ".sat";
            var workingDir = Directory.GetCurrentDirectory();
            if (File.Exists(workingDir + fullPath))
            {
                var msgBoxOverwrite = new MessageBox("", $"{fullPath} already exists. Overwrite?", save);
                msgBoxOverwrite.ShowDialog();
            }
            else
                save();

            void save()
            {
                Server.StartSaving();
                tag.Add(world.SaveToTag());
                SaveFile.Save(tag, name);
                Server.FinishSaving();
                getSaveName.Hide();
                box.GetWindow().Hide();
            }
        }
    }
    private void SendPendingChunks(Server server)
    {
        foreach (var pl in server.Players?.GetList())
        {
            for (int i = 0; i < ChunksPerTick && pl.PendingChunks.Count > 0; i++)
            {
                var first = pl.PendingChunks.First();
                pl.PendingChunks.Remove(first.Key);
                pl.SentChunks.Add(first.Key);
                PacketChunk.Send(server, first.Key.map, first.Value, pl);
            }
        }
    }
}
