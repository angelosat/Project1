using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Entities;
using Project1.Core.Graphics;
using Project1.Core.Networking;
using Project1.Core.Rendering;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Input;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core.Input;

[EnsureStaticCtorCall]
public sealed class ToolManager : IInputEventHandler
{
    static ToolManager _instance;
    static readonly HotkeyCategory HotkeyContextDebug = new("Debug");
    static readonly HotkeyCategory HotkeyContextTargeting = new("Targeting");
    static readonly ToolControlActor ToolControlActor = new();
    static Control ToolHelpTextGui;

    readonly Type DefaultToolType = typeof(ToolManagement);
    Action? unsub;

    public ToolManager()
    {
        this.ActiveTool = this.GetDefaultTool();
    }
    static ToolManager()
    {
        HotkeySettings.RegisterHotkey(HotkeyContextTargeting, "Ignore entity mouse hover", ToggleEntityTargeting, System.Windows.Forms.Keys.V);
        HotkeySettings.RegisterHotkey(HotkeyContextTargeting, "Rotate camera left", () => Ingame.MainViewportCamera.RotateClockwise(), System.Windows.Forms.Keys.Oemcomma);
        HotkeySettings.RegisterHotkey(HotkeyContextTargeting, "Rotate camera right", () => Ingame.MainViewportCamera.RotateCounterClockwise(), System.Windows.Forms.Keys.OemPeriod);

        HotkeySettings.RegisterHotkey(HotkeyContextTargeting, "Rotate construction clockwise", () => CurrentTool.RotateClockwise(), System.Windows.Forms.Keys.E);
        HotkeySettings.RegisterHotkey(HotkeyContextTargeting, "Rotate construction anticlockwise", () => CurrentTool.RotateAntiClockwise(), System.Windows.Forms.Keys.Q);

        HotkeySettings.RegisterHotkey(HotkeyContextDebug, "Toggle draw regions", ToggleDrawRegions, System.Windows.Forms.Keys.F7);
        HotkeySettings.RegisterHotkey(HotkeyContextDebug, "Open console", () => ServerConsole.Instance.Toggle(), System.Windows.Forms.Keys.Oemtilde);
        HotkeySettings.RegisterHotkey(HotkeyContextDebug, "Open debug console", DebugConsole.Toggle, System.Windows.Forms.Keys.Oem5);
        HotkeySettings.RegisterHotkey(HotkeyContextDebug, "Spawn objects", () => ObjectTemplatesWindow.Instance.ToggleSmart(), System.Windows.Forms.Keys.O);
    }

    public ControlTool ActiveTool { get; private set; }
    public static InteractionTarget CurrentTarget => Instance.ActiveTool != null ? (Instance.ActiveTool.Target ?? InteractionTarget.Null) : InteractionTarget.Null;
    public static ControlTool CurrentTool => Instance.ActiveTool;
    public static ToolManager Instance => _instance ??= new ToolManager();
    public static InteractionTarget? LastValidTarget
    {
        get
        {
            if (Instance.ActiveTool is not null)
            {
                if (Instance.ActiveTool.Target != null && Instance.ActiveTool.Target.Type != TargetType.Null)
                    return Instance.ActiveTool.Target;
                else
                    return Instance.ActiveTool.TargetLast;
            }
            return null;
        }
    }

    public static bool Clear()
    {
        if (Instance.ActiveTool.GetType() != Instance.DefaultToolType)
        {
            //Instance.ActiveTool = null;
            Instance.SetActiveTool(null);
            return true;
        }
        return false;
    }
    public void HandleKeyDown(System.Windows.Forms.KeyEventArgs e)
    {
        if (e.Handled)
            return;

        if (this.ActiveTool is null)
            return;

        if (HotkeySettings.Press(e.KeyCode, HotkeyContextTargeting) ||
            HotkeySettings.Press(e.KeyCode, HotkeyContextDebug))
        {
            e.Handled = true;
            return;
        }

        this.ActiveTool.HandleKeyDown(e);
    }
    public void HandleKeyPress(System.Windows.Forms.KeyPressEventArgs e)
    {
        if (e.Handled)
            return;
        this.ActiveTool?.HandleKeyPress(e);
    }
    public void HandleKeyUp(System.Windows.Forms.KeyEventArgs e)
    {
        if (e.Handled)
            return;
        if (HotkeySettings.Release(e.KeyCode))
        {
            e.Handled = true;
            return;
        }
        this.ActiveTool?.HandleKeyUp(e);
    }
    public void HandleLButtonDoubleClick(System.Windows.Forms.HandledMouseEventArgs e)
    {
        this.ActiveTool?.HandleLButtonDoubleClick(e);
    }
    public void HandleLButtonDown(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.ActiveTool is null)
            return;
        if (this.ActiveTool.MouseLeftPressed(e) == ControlTool.Messages.Remove)
            //this.ActiveTool = this.GetDefaultTool();
            this.SetActiveTool(this.GetDefaultTool());
    }
    public void HandleLButtonUp(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.ActiveTool is null)
            return;
        if (this.ActiveTool.MouseLeftUp(e) == ControlTool.Messages.Remove)
            //this.ActiveTool = this.GetDefaultTool();
            this.SetActiveTool(this.GetDefaultTool());
    }
    public void HandleMButtonUp(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.ActiveTool is null)
            return;
        if (this.ActiveTool.MouseMiddleUp(e) == ControlTool.Messages.Remove)
            //this.ActiveTool = this.GetDefaultTool();
            this.SetActiveTool(this.GetDefaultTool());
    }
    public void HandleMiddleDown(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.ActiveTool is null)
            return;
        if (this.ActiveTool.MouseMiddleDown(e) == ControlTool.Messages.Remove)
            //this.ActiveTool = this.GetDefaultTool();
            this.SetActiveTool(this.GetDefaultTool());
    }
    public void HandleMiddleUp(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.ActiveTool is null)
            return;
        if (this.ActiveTool.MouseMiddleUp(e) == ControlTool.Messages.Remove)
            //this.ActiveTool = this.GetDefaultTool();
            this.SetActiveTool(this.GetDefaultTool());
    }
    public void HandleMouseMove(System.Windows.Forms.HandledMouseEventArgs e)
    {
        this.ActiveTool?.HandleMouseMove(e);
    }
    public void HandleMouseWheel(System.Windows.Forms.HandledMouseEventArgs e)
    {
        this.ActiveTool?.HandleMouseWheel(e);
    }
    public void HandleRButtonDown(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.ActiveTool is null)
            return;
        if (this.ActiveTool.MouseRightDown(e) == ControlTool.Messages.Remove)
            //this.ActiveTool = this.GetDefaultTool();
            this.SetActiveTool(this.GetDefaultTool());
    }
    public void HandleRButtonUp(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.ActiveTool is null)
            return;
        if (this.ActiveTool.MouseRightUp(e) == ControlTool.Messages.Remove)
            //this.ActiveTool = this.GetDefaultTool();
            this.SetActiveTool(this.GetDefaultTool());
    }
    public static void SetTool(ControlTool tool)
    {
        //ScreenManager.CurrentScreen.ToolManager.ActiveTool = tool;
        ScreenManager.CurrentScreen.ToolManager.SetActiveTool(tool);
    }
    public void Update(MapBase map, SceneState scene)
    {
        this.ActiveTool?.Update(scene);
        foreach (var pl in GetOtherPlayers(map))
            pl.CurrentTool?.UpdateRemote(pl.Target);
    }

    internal void Bind(MapBase map)
    {
        unsub?.Invoke();
        unsub = null;
        unsub += map.Events.ListenTo<PlayerControlActorEvent>(OnPlayerControlActor);
    }
    internal void DrawAfterWorld(MySpriteBatch sb, RenderContext ctx)
    {
        if (this.ActiveTool is null)
            return;
        this.ActiveTool.DrawAfterWorld(sb, ctx);
        sb.Flush();
    }
    internal void DrawBeforeWorld(MySpriteBatch sb, RenderContext ctx)
    {
        if (this.ActiveTool is null)
            return;
        this.ActiveTool.DrawBeforeWorld(sb, ctx);
    }
    internal void DrawPlayerMousePointers(SpriteBatch sb, MapView viewport)
    {
        var map = viewport.Map;
        var camera = viewport.Camera;
        foreach (var pl in GetOtherPlayers(map))
        {
            pl.Target.Map = map;
            pl.Target.World = map.World;
            if (pl.Target.Type != TargetType.Null && pl.Target.Exists)
            {
                Vector2 pos = GetSmoothedMousePosition(viewport, pl);
                Icon.CursorGrayscale.Draw(sb, new Vector2((int)pos.X, (int)pos.Y), pl.Color, Vector2.Zero, Vector2.One);
                pl.CurrentTool.DrawIcon(sb, pos + new Vector2(Icon.Cursor.AtlasToken.Rectangle.Width, 0));
                UIManager.DrawStringOutlined(sb, pl.CurrentTool.GetType().Name, pos, new Vector2(.5f, 1));
                UIManager.DrawStringOutlined(sb, pl.Name, pos, new Vector2(.5f, 2));
            }
        }
    }
    internal void DrawUI(SpriteBatch sb, MapView viewport)
    {
        if (this.ActiveTool is null)
            return;
        sb.Begin();
        var map = viewport.Map;
        var camera = viewport.Camera;
        this.DrawPlayerMousePointers(sb, viewport);
        this.ActiveTool.DrawUI(sb, viewport);
        foreach (var pl in GetOtherPlayers(map))
            if (pl.CurrentTool is not null && pl.Target.Type == TargetType.Entity && pl.Target.Exists)
                pl.Target.Object.GetScreenBounds(viewport).DrawHighlightBorder(sb, pl.Color, camera.Zoom);
        sb.End();
    }
    internal ControlTool GetDefaultTool()
    {
        return Activator.CreateInstance(DefaultToolType) as ControlTool;
    }
    internal void SetActiveTool(ControlTool tool)
    {
        this.ActiveTool?.CleanUp();
        this.ActiveTool = tool ?? this.GetDefaultTool();
        this.ActiveTool.Manager = this;
        Ingame.Instance.Events.Post(new PlayerChangedActiveToolEvent(this.ActiveTool));
        //ToolHelpTextGui ??= new GroupBox(256, 32);
        ToolHelpTextGui ??= new GroupBox();// 256, 32);
        if (!this.ActiveTool.HelpText.IsNullEmptyOrWhiteSpace())
        {
            // show movable window with tool help text
            ToolHelpTextGui.ClearControls();
            ToolHelpTextGui.AddControls(new LabelNew(this.ActiveTool.HelpText) { MouseThrough = true, BackgroundColor = Color.Black * .5f });
            ToolHelpTextGui.AnchorTo(() => new Vector2(UIManager.Width / 2f, UIManager.Height /4f) , Vector2.One * .5f);
            ToolHelpTextGui.MouseThrough = true;
            //ToolHelpTextGui.FlashingBorder = true;
            ToolHelpTextGui.Show();
        }
        else
            ToolHelpTextGui.Hide();
    }

    private static void DrawPlayersBlockMouseover(MySpriteBatch sb, RenderContext ctx)
    {
        var map = ctx.Map;
        var renderer = ctx.Renderer;
        foreach (var pl in GetOtherPlayers(map))
            if (pl.CurrentTool is not null)
                if (pl.Target.Type == TargetType.Cell)
                    renderer.DrawBlockMouseover(sb, pl.Target.Global, pl.Color);
    }
    private static IEnumerable<PlayerData> GetOtherPlayers(MapBase map)
    {
        return map.Net.GetPlayers();
    }
    private static Vector2 GetSmoothedMousePosition(MapView viewport, PlayerData pl)
    {
        //Vector2 pos = camera.GetScreenPosition(pl.Target);
        var pos = viewport.GetScreenPosition(pl.Target);
        if (pl.LastPointer.HasValue)
        {
            var lastpos = pl.LastPointer.Value;
            var diff = pos - lastpos;
            pos = lastpos + diff * .1f;
        }
        pl.LastPointer = pos;
        return pos;
    }
    private void OnPlayerControlActor(PlayerControlActorEvent e)
    {
        var actor = e.Actor;
        var net = e.Actor?.Net ?? e.LastActor.Net;
        net.MainView.ToggleFollow(actor);
        SetTool(actor is not null ? ToolControlActor : null);
    }
    private static void ToggleDrawRegions()
    {
        Engine.DrawRegions = !Engine.DrawRegions;
    }
    private static void ToggleEntityTargeting()
    {
        Controller.BlockTargeting = !Controller.BlockTargeting;
        Client.Instance.ConsoleBox.Write("Block targeting " + (Controller.BlockTargeting ? "on" : "off"));
    }
}
