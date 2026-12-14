using Microsoft.Xna.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Linq;

namespace Project1.Core.UI.Settings;

class VideoSettings : GameSettings
{
    internal static WindowMode CurrentWindowMode { get; set; }
    internal static Point CurrentResolution { get; set; }

    static VideoSettings()
    {
        var video = Engine.Config.Descendants("Video").FirstOrDefault();

        CurrentWindowMode = Engine.GetWindowMode();

        CurrentResolution = new Point(
            (int?)video?.Element("Resolution")?.Element("Width")
                ?? Game1.Instance.graphics.PreferredBackBufferWidth,
            (int?)video?.Element("Resolution")?.Element("Height")
                ?? Game1.Instance.graphics.PreferredBackBufferHeight);
    }
    GroupBox _Gui;
    internal override GroupBox Gui => this._Gui ??= this.CreateGui();
    internal override string Name => "Video";
    ComboBoxFinalFinal<Point> _comboResolutions;
    ComboBoxFinalFinal<WindowMode> _comboWindowModes;
    bool _tempFullscreen;
    Rectangle _tempResolution;
    WindowMode _tempWindowMode;

    GroupBox CreateGui()
    {
        //this._tempWindowMode = Engine.GetWindowMode();
        this._tempWindowMode = CurrentWindowMode;
        var box = new GroupBox("Video");
        var modes = Game1.Instance.graphics.GraphicsDevice.Adapter.SupportedDisplayModes;

        var colormodes = modes.TakeWhile(mode => mode.Format.ToString() == "Color");

        //this._tempResolution = Game1.Instance.Window.ClientBounds;
        this._tempResolution = new Rectangle(
            0,
            0,
            CurrentResolution.X,
            CurrentResolution.Y);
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


        this._comboWindowModes = new ComboBoxFinalFinal<WindowMode>(
            Enum.GetValues<WindowMode>(),
            this._tempWindowMode,
            150,
            mode => mode.ToString());

        this._comboWindowModes.SelectionChanged += (sender, e) =>
        {
            this._tempWindowMode = e.SelectedItem;
            UpdateControls();
            this.MarkDirty();
        };

        //box.AddControlsVertically(this._comboWindowModes);//, this._comboResolutions);//, chkFullscreen); // fullscreen tickbox not required because i enable borderless fullscreen when the desktop resolution is selected
        //if (this._tempWindowMode != WindowMode.BorderlessFullscreen)
        //    box.AddControlsBottomLeft(this._comboResolutions);
        UpdateControls();
        return box;

        void UpdateControls()
        {
            box.Controls.Clear();

            if (this._tempWindowMode == WindowMode.BorderlessFullscreen)
                box.AddControlsVertically(this._comboWindowModes);
            else
                box.AddControlsVertically(
                    this._comboWindowModes,
                    this._comboResolutions);
        }
    }
    internal override void Apply()
    {
        CurrentWindowMode = this._tempWindowMode;

        CurrentResolution = new Point(
            this._tempResolution.Width,
            this._tempResolution.Height);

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
    
    internal override void Cancel()
    {
        this._tempWindowMode = CurrentWindowMode;

        this._tempResolution = new Rectangle(
            0,
            0,
            CurrentResolution.X,
            CurrentResolution.Y);

        this._comboWindowModes.SetSelectedItem(this._tempWindowMode);
        this._comboResolutions.SetSelectedItem(
            new Point(CurrentResolution.X, CurrentResolution.Y));

        this._comboResolutions.Active =
            this._tempWindowMode != WindowMode.BorderlessFullscreen;

        this.MarkClean();
    }

    protected override void SetDefaults()
    {
        var desktop = Game1.Instance.GraphicsDevice.Adapter.CurrentDisplayMode;

        this._tempWindowMode = WindowMode.BorderlessFullscreen;

        this._tempResolution = new Rectangle(
            0,
            0,
            desktop.Width,
            desktop.Height);

        this._comboWindowModes.SetSelectedItem(this._tempWindowMode);
        this._comboResolutions.SetSelectedItem(
            new Point(desktop.Width, desktop.Height));

        this._comboResolutions.Active = false;
    }
}
