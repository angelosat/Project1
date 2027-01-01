using Project1.Core.Networking;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.UI;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Project1.Core.Serialization;

static class SaveFileManager
{
    public static readonly ObservableCollection<SaveFile> SaveFiles = [];

    public static Control Gui => field ??= CreateGui();

    public static void Delete(SaveFile save)
    {
        SaveFiles.Remove(save);
        save.File.Delete();
    }
    public static void Load(SaveFile item)
    {
        Server.Start();

        StaticMap map = null!;

        //var loadingTasks = new (string Label, Action Action)[]
        //{
        //("Loading map", () => map = item.World.Map),
        //("Initializing undiscovered areas", () => map.InitUndiscoveredAreas()),
        //("Initializing", () => map.Init())
        //};
        StaticWorld world = null!;

        var loadingTasks = new List<(string Label, Action Action)>();
        loadingTasks.Add(("Reading save file", () =>
        {
            world = item.LoadWorld(loadingTasks);

            //loadingTasks.AddRange(world.Map.GetInitializationTasks());
        }
        ));
        //var taskss = new List<(string Label, Action Action)>();
        //taskss.Add(("Loading", () =>
        //{
        //    foreach (var task in loadingTasks.ToList().Select(a => a.Action))
        //        task.Invoke();
        //}
        //));


        //loadingTasks.Add(("Reading save file", () =>
        //{
        //    world = item.LoadWorld(loadingTasks);

        //    loadingTasks.Add(
        //        ("Initializing undiscovered areas", () => world.Map.InitUndiscoveredAreas()));

        //    loadingTasks.Add(
        //        ("Initializing", () => world.Map.Init()));
        //}));

        var progress = new LoadingProgress();
        var loadingDialog = new DialogLoading("Please wait...", progress);

        loadingDialog.ShowDialog();
        var stopwatch = Stopwatch.StartNew();
        Game1.Instance.LoadingTasks = new LoadingTaskRunner(
            loadingTasks,
            //taskss,
            progress,
            () =>
            {
                stopwatch.Stop();

                Debug.WriteLine(
                    $"[LOAD] Total loading time: {stopwatch.Elapsed.TotalSeconds:F2}s");

                loadingDialog.Close();

                string localHost = "127.0.0.1";
                UIConnecting.Create(localHost);

                Server.Instance.SetWorld(item.World);
                item.World.Events.Post(new WorldLoadedEvent(item.World));
                var map = item.World.Map;

                Server.Instance.AddMap(map);
                Server.Instance.ViewMap(map.ID).SnapToMapCenter();

                Client.Instance.Connect(
                    localHost,
                    "host",
                    a => LobbyWindow.Instance.Console.Write("Connected to " + localHost));
            });

    }
    //public static void Load(SaveFile item)
    //{
    //    Server.Start();

    //    StaticMap map = null!;
    //    DialogLoading.AddTask(
    //        "Loading map",
    //        () => map = item.World.Map);
    //    DialogLoading.AddTask(
    //        "Initializing undiscovered areas",
    //        () => map.InitUndiscoveredAreas());
    //    DialogLoading.AddTask(
    //       "Initializing",
    //       () => map.Init());
    //    DialogLoading.Start(() =>
    //    {
    //        string localHost = "127.0.0.1";
    //        UIConnecting.Create(localHost);
    //        Server.Instance.SetWorld(item.World);
    //        item.World.Events.Post(new WorldLoadedEvent(item.World));
    //        Server.Instance.AddMap(map);
    //        Server.Instance.ViewMap(map.ID).SnapToMapCenter();
    //        Client.Instance.Connect(localHost, "host", a => { LobbyWindow.Instance.Console.Write("Connected to " + localHost); });
    //    });
    //}

    internal static Control InitGui()
    {
        //Refresh();
        Debug.WriteLine($"Before Refresh: {SaveFiles.Count}");
        Refresh();
        Debug.WriteLine($"After Refresh: {SaveFiles.Count}");
        return Gui;
    }
    internal static void Refresh()
    {
        SaveFiles.Clear();
        var directory = new DirectoryInfo(SaveFile.SaveFolderFullPath);
        if (!Directory.Exists(directory.FullName))
            Directory.CreateDirectory(directory.FullName);
        var files = directory.GetFiles();
        var savefiles = files.Select(SaveFile.Load);
        var ordered = savefiles.OrderByDescending(s => s.Header.CreationTime);
        foreach (var s in ordered)
            SaveFiles.Add(s);
    }

    private static Panel CreateGui()
    {
        var box = ScrollableBoxNewNewNew.FromContentsSize(SaveFile.Gui.Width, SaveFile.Gui.Width, ScrollModes.Vertical)
            .AddControls(new ListBoxFinalObservable<SaveFile>(SaveFiles));
        return box.ToPanel();
    }
}
