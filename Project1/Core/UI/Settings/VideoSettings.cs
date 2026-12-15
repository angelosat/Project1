using Microsoft.Xna.Framework;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Linq;

namespace Project1.Core.UI.Settings;

class VideoSettings : GameSettings
{
    internal static WindowMode CurrentWindowMode { get; set; }
    internal static Point CurrentResolution { get; set; }
    const int FpsDisplayRefreshRate = 0;

    internal static int CurrentMaxFps { get; set; }

    float _tempMaxFps;
    bool _tempUseDisplayRefreshRate;

    Control _maxFpsSlider;
    Control _chkDisplayRefreshRate;
    static VideoSettings()
    {
        var video = Engine.Config.Descendants("Video").FirstOrDefault();
        CurrentMaxFps = (int?)video?.Element("MaxFps") ?? FpsDisplayRefreshRate;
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
        this._tempWindowMode = CurrentWindowMode;
        var box = new GroupBox("Video");
        var modes = Game1.Instance.graphics.GraphicsDevice.Adapter.SupportedDisplayModes;

        var colormodes = modes.TakeWhile(mode => mode.Format.ToString() == "Color");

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
            res => $"{res.X} x {res.Y}");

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

            this.UpdateControls(box);

            this.MarkDirty();
        };
        this._tempUseDisplayRefreshRate = CurrentMaxFps == FpsDisplayRefreshRate;

        this._tempMaxFps = this._tempUseDisplayRefreshRate
            ? Math.Clamp(Game1.Instance.GetDisplayRefreshRate(), 30, 240)
            : CurrentMaxFps;

        this._maxFpsSlider = SliderNew.CreateWithLabel(
            "Maximum FPS",
            () => this._tempMaxFps,
            value =>
            {
                this._tempMaxFps = value;
                this.MarkDirty();
            },
            150,
            30,
            240,
            1,
            "0 FPS");

        this._chkDisplayRefreshRate = new CheckBoxNew(
            "Display refresh rate",
            () =>
            {
                this._tempUseDisplayRefreshRate = !this._tempUseDisplayRefreshRate;

                this.UpdateControls(this._Gui);
                this.MarkDirty();
            },
            () => this._tempUseDisplayRefreshRate);

        this.UpdateControls(box);
        return box;
    }
    void UpdateControls(GroupBox box)
    {
        box.Controls.Clear();

        if (this._tempWindowMode == WindowMode.Windowed)
            box.AddControlsVertically(
                this._comboWindowModes,
                this._comboResolutions,
                this._chkDisplayRefreshRate);
        else
            box.AddControlsVertically(
                this._comboWindowModes,
                this._chkDisplayRefreshRate);

        if (!this._tempUseDisplayRefreshRate)
            box.AddControlsBottomLeft(this._maxFpsSlider);
    }

    internal override void Apply()
    {
        this.Apply(() => { });
    }

    internal override void Apply(Action onApplied)
    {
        var previousWindowMode = CurrentWindowMode;
        var previousResolution = CurrentResolution;

        var newResolution = new Point(
            this._tempResolution.Width,
            this._tempResolution.Height);

        if (this._tempWindowMode == previousWindowMode &&
            newResolution == previousResolution)
        {
            this.CommitSettings();
            this.MarkClean();
            onApplied();
            return;
        }

        Game1.Instance.ApplyVideoSettings(
            this._tempWindowMode,
            newResolution);

        new VideoSettingsConfirmation(
            () =>
            {
                this.CommitSettings();
                this.MarkClean();
                onApplied();
            },
            () =>
            {
                Game1.Instance.ApplyVideoSettings(
                    previousWindowMode,
                    previousResolution);

                onApplied();
            })
            .ShowDialog();
    }

    void CommitSettings()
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

        CurrentMaxFps = this._tempUseDisplayRefreshRate
            ? FpsDisplayRefreshRate
            : (int)Math.Round(this._tempMaxFps);

        video.GetOrCreateElement("MaxFps").Value =
            CurrentMaxFps.ToString();

        Game1.Instance.ApplyMaxFps(CurrentMaxFps);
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

        this._tempUseDisplayRefreshRate = CurrentMaxFps == FpsDisplayRefreshRate;

        this._tempMaxFps = this._tempUseDisplayRefreshRate
            ? Math.Clamp(Game1.Instance.GetDisplayRefreshRate(), 30, 240)
            : CurrentMaxFps;

        //this._chkDisplayRefreshRate.SetChecked(this._tempUseDisplayRefreshRate);

        this.UpdateControls(this._Gui);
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
        this._tempUseDisplayRefreshRate = true;
        this._tempMaxFps = Math.Clamp(Game1.Instance.GetDisplayRefreshRate(), 30, 240);
        this.UpdateControls(this._Gui);
    }
}

class VideoSettingsConfirmation : Window
{
    const int DurationSeconds = 15;

    readonly long _deadline =
        Environment.TickCount64 + DurationSeconds * 1000;

    readonly Action _keepAction;
    readonly Action _revertAction;

    readonly ChangeNotifier _countdownNotifier = new();

    int _remainingSeconds = DurationSeconds;

    bool _completed;

    public VideoSettingsConfirmation(Action keepAction, Action revertAction)
    {
        this.Title = "Keep These Display Settings?";
        this.Closable = false;
        this.AutoSize = true;

        this._keepAction = keepAction;
        this._revertAction = revertAction;

        var countdown = new LabelNew(() =>
            $"Reverting to previous settings in {this._remainingSeconds} seconds...")
            .InvalidateOn(this._countdownNotifier);

        var buttons = new GroupBox();

        buttons.AddControlsHorizontally(
            new Button("Keep Changes", () => this.Complete(this._keepAction), 100),
            new Button("Revert", () => this.Complete(this._revertAction), 100));

        this.Client.AddControlsVertically(countdown, buttons);
    }

    public override void Update()
    {
        base.Update();

        if (this._completed)
            return;

        var remaining = Math.Max(
            0,
            this._deadline - Environment.TickCount64);

        int seconds = (int)Math.Ceiling(remaining / 1000d);

        if (seconds != this._remainingSeconds)
        {
            this._remainingSeconds = seconds;
            this._countdownNotifier.Notify();
        }

        if (remaining == 0)
            this.Complete(this._revertAction);
    }

    void Complete(Action action)
    {
        if (this._completed)
            return;

        this._completed = true;
        this.Hide();

        action();
    }
}
