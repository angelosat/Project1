using Microsoft.Xna.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Xml.Linq;

namespace Project1.Core.UI.Settings;

class InterfaceSettings : GameSettings
{

    Color _prevPrimary, _prevSecondary;

    internal const float DefaultGuiScale = 2f;

    internal const bool DefaultMouseTooltip = true;

    internal const float DefaultTooltipDelay = 0.2f;

    private static float _guiScale;

    internal static readonly Color DefaultTintPrimary = Color.SteelBlue;

    internal static readonly Color DefaultTintSecondary = Color.DarkSlateGray;

    public static readonly XElement XMouseTooltip;

    public static readonly XElement XRoot;

    public static readonly XElement XScale;

    public static readonly XElement XTintPrimary;

    public static readonly XElement XTintSecondary;

    public static readonly XElement XTooltipDelay;

    GroupBox _Gui;

    float _tmpGuiScale, _tmpTooltipDelay;

    bool _tmpMouseTooltip;

    static InterfaceSettings()
    {
        XRoot = Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Interface");

        XTintPrimary = XRoot.GetOrCreateElement("Colors").GetOrCreateElement("Primary");
        XTintSecondary = XRoot.GetOrCreateElement("Colors").GetOrCreateElement("Secondary");
        XScale = XRoot.GetOrCreateElement("Scale");
        XMouseTooltip = XRoot.GetOrCreateElement("MouseTooltip");
        XTooltipDelay = XRoot.GetOrCreateElement("TooltipDelay");

        GuiScale = LoadGuiScale();
        TintPrimary = LoadTintPrimary();
        TintSecondary = LoadTintSecondary();
        MouseTooltip = LoadMouseTooltip();
        TooltipDelay = LoadTooltipDelay();
    }

    internal static event Action<float, float> GuiScaleChanged;

    GroupBox CreateGui()
    {
        this.ResetTemporaryValues();
        this._prevPrimary = TintPrimary;
        this._prevSecondary = TintSecondary;
        return new GroupBox() { Name = "Interface" }.AddControlsVertically(
                //SliderNew.CreateWithLabel("UI Scale", () => this._tmpGuiScale, v => { this._tmpGuiScale = v; this.MarkDirty(); }, 100, 1, 3, 1f, "0%"),
                SliderNew.CreateWithLabel("UI Scale", () => this._tmpGuiScale, v => { this._tmpGuiScale = v; this.MarkDirty(); }, 100, 1, 3, 1f, "0x"),
                SliderNew.CreateWithLabel("Tooltip Delay", () => this._tmpTooltipDelay, v =>
                {
                    this._tmpTooltipDelay = v; this.MarkDirty();
                }, 100, 0, 2, 0.1f, "0.0s"),
                new CheckBoxNew("Mouse Tooltip", () =>
                {
                    this._tmpMouseTooltip = !this._tmpMouseTooltip; this.MarkDirty();
                }, () => this._tmpMouseTooltip)
                { HoverText = "Anchor tooltips to the mouse." },
                new GroupBox().AddControlsHorizontally(new ButtonColorNew(() => UIManager.TintPrimary, c =>
                {
                    TintPrimary = c;
                    this.MarkDirty();
                }), new Label("UI tint primary")),
                new GroupBox().AddControlsHorizontally(new ButtonColorNew(() => UIManager.TintSecondary, c =>
                {
                    TintSecondary = c; this.MarkDirty();
                }), new Label("UI tint secondary"))
            ) as GroupBox;
    }

    void ResetTemporaryValues()
    {
        this._tmpGuiScale = GuiScale;
        this._tmpTooltipDelay = TooltipDelay;
        this._tmpMouseTooltip = MouseTooltip;
    }

    internal override void ResetToDefaults()
    {
        this._tmpGuiScale = DefaultGuiScale;
        this._tmpTooltipDelay = DefaultTooltipDelay;
        this._tmpMouseTooltip = DefaultMouseTooltip;
        TintPrimary = DefaultTintPrimary;
        TintSecondary = DefaultTintSecondary;

        this.MarkDirty();
    }

    internal override void Apply()
    {
        GuiScale = this._tmpGuiScale;
        TooltipDelay = this._tmpTooltipDelay;
        MouseTooltip = this._tmpMouseTooltip;

        XScale.Value = GuiScale.ToString();
        XMouseTooltip.Value = MouseTooltip.ToString();
        XTooltipDelay.Value = TooltipDelay.ToString();

        XTintPrimary.Value = TintPrimary.PackedValue.ToString("x");
        XTintSecondary.Value = TintSecondary.PackedValue.ToString("x");

        this._prevPrimary = TintPrimary;
        this._prevSecondary = TintSecondary;
    }

    internal override void Cancel()
    {
        TintPrimary = this._prevPrimary;
        TintSecondary = this._prevSecondary;

        this.ResetTemporaryValues();
        this.MarkClean();
    }

    internal static float LoadGuiScale()
    {
        return float.TryParse(XScale.Value, out float scale)
            ? scale
            : DefaultGuiScale;
    }

    internal static bool LoadMouseTooltip()
    {
        return !bool.TryParse(XMouseTooltip.Value, out bool value) || value;
    }

    internal static Color LoadTintPrimary()
    {
        Color color = DefaultTintPrimary;
        if (uint.TryParse(XTintPrimary.Value, System.Globalization.NumberStyles.HexNumber, null, out uint packed))
            color.PackedValue = packed;

        return color;
    }

    internal static Color LoadTintSecondary()
    {
        Color color = DefaultTintSecondary;
        if (uint.TryParse(XTintSecondary.Value, System.Globalization.NumberStyles.HexNumber, null, out uint packed))
            color.PackedValue = packed;

        return color;
    }

    internal static float LoadTooltipDelay()
    {
        return float.TryParse(XTooltipDelay.Value, out float value)
            ? value
            : DefaultTooltipDelay;
    }

    internal override GroupBox Gui => this._Gui ??= this.CreateGui();

    internal static float GuiScale
    {
        get => _guiScale;
        set
        {
            if (_guiScale == value)
                return;

            float previous = _guiScale;
            _guiScale = value;

            GuiScaleChanged?.Invoke(previous, value);
        }
    }

    internal static bool MouseTooltip { get; set; }

    internal override string Name => "Interface";

    internal static Color TintPrimary { get; set; }

    internal static Color TintSecondary { get; set; }

    internal static float TooltipDelay { get; set; }
}
