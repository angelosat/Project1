using Microsoft.Xna.Framework;
using Project1.Core.Networking;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.UI;
using Project1.Core.UI.Hud;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core;

abstract class GameMode
{
    static List<GameMode> _Registry;
    static public GameMode Current;
    public static readonly GameMode StaticMaps = new GameModeStaticMaps();

    protected List<GameSystem> GameComponents = new List<GameSystem>();
    public string Name;

    static public List<GameMode> Registry
    {
        get
        {
            if (_Registry == null)
            {
                _Registry =
                [
                    StaticMaps
                ];
            }
            return _Registry;
        }
    }

    public abstract GameScreen GetWorldSelectScreen(INetEndpoint net);
    public abstract bool IsPlayerWithinRangeForPacket(PlayerData playerData, Vector3 packetEventGlobal);
    public virtual void OnHudCreated(Hud hud)
    {
        foreach (var comp in this.GameComponents)
            comp.OnHudCreated(hud);
    }
    public virtual void OnIngameMenuCreated(IngameMenu menu) { }
    public virtual void ParseCommand(NetEndpoint net, string command)
    {

    }

    internal virtual void AllChunksReceived(NetEndpoint net, MapId mapid) { }
    internal virtual void ChunkReceived(Server server, int playerid, MapId mapid, IntVec2 chunkCoords) { }
    internal virtual IEnumerable<(string label, Action action)> GetMapInitializationTasks(MapBase map) => [];
    internal virtual IEnumerable<(string label, Action<WorldBase> world)> GetInitTasks() => [];
    internal virtual Control GetNewGameGui(Action cancelAction) { return null; }
    internal virtual void HandleEvent(NetEndpoint world, GameEvent e) { }
    internal virtual void HandleEvent(NetEndpoint net, object e, object[] p) { }
    internal abstract Control LoadGame();
    internal virtual void MapReceived(MapBase map) { }
    internal virtual void MapsReceived(Client client) { }
    internal abstract void OnMainMenuCreated(MainMenuWindow mainmenu);
    internal virtual void PlayerConnected(Server server, PlayerData player) { }
    internal virtual void PlayerIDAssigned(Client client) { }
    internal virtual void Update(Client client) { }
    internal virtual void Update(Server server) { }
}
