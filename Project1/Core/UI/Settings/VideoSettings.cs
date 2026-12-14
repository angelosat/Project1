using Microsoft.Xna.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Linq;

namespace Project1.Core.UI.Settings;

class VideoSettings : GameSettings
{
    GroupBox _Gui;
    internal override GroupBox Gui => this._Gui ??= this.CreateGui();
    internal override string Name => "Video";
    ComboBoxFinalFinal<Point> _comboResolutions;
    bool _tempFullscreen;
    Rectangle _tempResolution;
    WindowMode _tempWindowMode;

    GroupBox CreateGui()
    {
        this._tempWindowMode = Engine.GetWindowMode();
        var box = new GroupBox("Video");
        var modes = Game1.Instance.graphics.GraphicsDevice.Adapter.SupportedDisplayModes;

        var colormodes = modes.TakeWhile(mode => mode.Format.ToString() == "Color");

        this._tempResolution = Game1.Instance.Window.ClientBounds;
        Rectangle getCurrentClientBounds()
        {
            return this._tempResolution;
        }

        string getClientBoundsString(Rectangle dm)
        {
            return $"{dm.Width} x {dm.Height}";
        }

        var currentBounds = getCurrentClientBounds();

        var resolutions = colormodes
            .Select(mode => new Point(mode.Width, mode.Height))
            .Distinct()
            .ToList();

        var currentResolution = new Point(
            currentBounds.Width,
            currentBounds.Height);

        if (!resolutions.Contains(currentResolution))
            resolutions.Add(currentResolution);

        this._comboResolutions = new ComboBoxFinalFinal<Point>(
            resolutions,
            currentResolution,
            150,
            res => $"{res.X} x {res.Y}")
        {
            Active =
                this._tempWindowMode != WindowMode.BorderlessFullscreen
        };

        this._comboResolutions.SelectionChanged += (sender, e) =>
        {
            this._tempResolution = new Rectangle(
                0,
                0,
                e.SelectedItem.X,
                e.SelectedItem.Y);

            this.MarkDirty();
        };

        this._tempFullscreen = Game1.Instance.graphics.IsFullScreen;
        var chkFullscreen = new CheckBoxNew("Fullscreen", () => this._tempFullscreen = !this._tempFullscreen, () => this._tempFullscreen);


        var comboWindowMode = new ComboBoxFinalFinal<WindowMode>(
            Enum.GetValues<WindowMode>(),
            this._tempWindowMode,
            150,
            mode => mode.ToString());

        comboWindowMode.SelectionChanged += (sender, e) =>
        {
            this._tempWindowMode = e.SelectedItem;

            this._comboResolutions.Active =
                this._tempWindowMode != WindowMode.BorderlessFullscreen;

            this.MarkDirty();
        };

        box.AddControlsVertically(comboWindowMode, this._comboResolutions);//, chkFullscreen); // fullscreen tickbox not required because i enable borderless fullscreen when the desktop resolution is selected

        return box;
    }
    internal override void Apply()
    {
        var video = Engine.Config
            .GetOrCreateElement("Settings")
            .GetOrCreateElement("Video");

        video.GetOrCreateElement("WindowMode").Value =
            this._tempWindowMode.ToString();

        if (this._tempWindowMode != WindowMode.BorderlessFullscreen)
        {
            var resolution = video.GetOrCreateElement("Resolution");

            resolution.GetOrCreateElement("Width").Value =
                this._tempResolution.Width.ToString();

            resolution.GetOrCreateElement("Height").Value =
                this._tempResolution.Height.ToString();
        }

        Game1.Instance.ApplyVideoSettings();
    }
    //internal override void Apply()
    //{
    //    if (Game1.Instance.graphics.PreferredBackBufferHeight == this._tempResolution.Height &&
    //        Game1.Instance.graphics.PreferredBackBufferWidth == this._tempResolution.Width)
    //        return;

    //    Game1.Instance.graphics.PreferredBackBufferHeight = this._tempResolution.Height;
    //    Game1.Instance.graphics.PreferredBackBufferWidth = this._tempResolution.Width;

    //    Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Video").GetOrCreateElement("Resolution").GetOrCreateElement("Width").Value = this._tempResolution.Width.ToString();
    //    Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Video").GetOrCreateElement("Resolution").GetOrCreateElement("Height").Value = this._tempResolution.Height.ToString();
    //    Game1.Instance.graphics.IsFullScreen = this._tempFullscreen;

    //    // i've put this here before applychanges, because it i apply the changes with a resolution that equals the desktop resolution, then the window gets shrunk vertically to fit the title bar
    //    // when that happens, the window.clientbounds gets smaller but the graphics.prefferedbuffer remains the same
    //    // then the uimanager texture gets drawn distorted and the mouse cursor isn't mapped correctly to screen coordinates
    //    //System.Windows.Forms.Application.EnableVisualStyles();
    //    //System.Windows.Forms.Form gameForm = (System.Windows.Forms.Form)System.Windows.Forms.Control.FromHandle(Game1.Instance.Window.Handle);
    //    //if (Game1.Instance.GraphicsDevice.Adapter.CurrentDisplayMode is var mode && mode.Width == this._tempResolution.Width && mode.Height == this._tempResolution.Height)
    //    //    gameForm.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
    //    //else
    //    //    gameForm.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;

    //    //Game1.ToggleBorderlessFullscreen(); i made a workaround just below
    //    Game1.Instance.graphics.ApplyChanges();

    //    // workaround to fix wrong mouse pointer mapping when resolution intersects taskbar
    //    var winBounds = Game1.Instance.Window.ClientBounds;
    //    Game1.Instance.graphics.PreferredBackBufferHeight = Math.Min(Game1.Instance.graphics.PreferredBackBufferHeight, winBounds.Height);
    //    Game1.Instance.graphics.PreferredBackBufferWidth = Math.Min(Game1.Instance.graphics.PreferredBackBufferWidth, winBounds.Width);
    //    Game1.Instance.graphics.ApplyChanges();

    //    Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Video").GetOrCreateElement("Fullscreen").Value = this._tempFullscreen.ToString();
    //}
    internal override void Cancel()
    {
    }

    protected override void SetDefaults()
    {
        throw new NotImplementedException();
    }
}
