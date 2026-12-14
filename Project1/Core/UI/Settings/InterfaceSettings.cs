using Microsoft.Xna.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Xml.Linq;

namespace Project1.Core.UI.Settings;

class InterfaceSettings : GameSettings
{
    internal static event Action<float, float> GuiScaleChanged;

    private static float _guiScale;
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
    internal const float DefaultGuiScale = 2f;
    internal const bool DefaultMouseTooltip = true;

    //internal const float DefaultGuiScale = 2f;
    internal const float DefaultTooltipDelay = 0.2f;

    internal static readonly Color DefaultTintPrimary = Color.SteelBlue;
    internal static readonly Color DefaultTintSecondary = Color.DarkSlateGray;
    //internal static bool MouseTooltip { get; private set; } = LoadMouseTooltip();
    //internal static float TooltipDelay { get; private set; } =
    //    LoadTooltipDelay() * Ticks.PerSecond;

    //internal static float GuiScale { get; set; }
    internal static Color TintPrimary { get; set; }
    internal static Color TintSecondary { get; set; }
    internal static bool MouseTooltip { get; set; }
    internal static float TooltipDelay { get; set; }
    public static readonly XElement XMouseTooltip;// => XRoot.GetOrCreateElement("MouseTooltip");

    //public static XElement XRoot => Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Interface");
    //public static XElement XTintPrimary => XRoot.GetOrCreateElement("TintPrimary");
    //public static XElement XTintSecondary => XRoot.GetOrCreateElement("TintSecondary");
    //public static XElement XScale => XRoot.GetOrCreateElement("Scale");
    //public static XElement XMouseTooltip => XRoot.GetOrCreateElement("MouseTooltip"); 
    public static readonly XElement XRoot;// => Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Interface");
    public static readonly XElement XScale;// => XRoot.GetOrCreateElement("Scale");
    public static readonly XElement XTintPrimary;// => XRoot.GetOrCreateElement("TintPrimary");
    public static readonly XElement XTintSecondary;//=> XRoot.GetOrCreateElement("TintSecondary");
    public static readonly XElement XTooltipDelay;
    GroupBox _Gui;
    Color _prevPrimary, _prevSecondary;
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

    GroupBox CreateGui()
    {
        //this._tmpGuiScale = UIManager.Scale;
        //this._tmpTooltipDelay = TooltipManager.DelayInterval / Ticks.PerSecond;

        //this._prevPrimary = UIManager.TintPrimary;
        //this._prevSecondary = UIManager.TintSecondary;
        this.ResetTemporaryValues();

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
                    UIManager.TintPrimary = c; this.MarkDirty();
                }), new Label("UI tint primary")),
                new GroupBox().AddControlsHorizontally(new ButtonColorNew(() => UIManager.TintSecondary, c =>
                {
                    UIManager.TintSecondary = c; this.MarkDirty();
                }), new Label("UI tint secondary"))
            ) as GroupBox;
    }
    void ResetTemporaryValues()
    {
        this._tmpGuiScale = GuiScale;
        this._tmpTooltipDelay = TooltipDelay;
        this._tmpMouseTooltip = MouseTooltip;

        this._prevPrimary = TintPrimary;
        this._prevSecondary = TintSecondary;
    }

    protected override void SetDefaults()
    {
        this._tmpGuiScale = DefaultGuiScale;
        this._tmpTooltipDelay = DefaultTooltipDelay;
        this._tmpMouseTooltip = DefaultMouseTooltip;

        UIManager.TintPrimary = DefaultTintPrimary;
        UIManager.TintSecondary = DefaultTintSecondary;
    }
    internal override void Apply()
    {
        GuiScale = this._tmpGuiScale;
        TooltipDelay = this._tmpTooltipDelay;
        MouseTooltip = this._tmpMouseTooltip;

        TooltipManager.MouseTooltips = MouseTooltip;
        TooltipManager.DelayInterval = TooltipDelay;

        XScale.Value = GuiScale.ToString();
        XMouseTooltip.Value = MouseTooltip.ToString();
        XTooltipDelay.Value = TooltipDelay.ToString();

        XTintPrimary.Value = TintPrimary.PackedValue.ToString("x");
        XTintSecondary.Value = TintSecondary.PackedValue.ToString("x");
    }
    //internal override void Apply()
    //{
    //    UIManager.Scale = this._tmpGuiScale;
    //    TooltipManager.MouseTooltips = this._tmpMouseTooltip;
    //    TooltipManager.DelayInterval = this._tmpTooltipDelay * Ticks.PerSecond;

    //    XScale.Value = this._tmpGuiScale.ToString();
    //    XMouseTooltip.Value = this._tmpMouseTooltip.ToString();
    //    XTooltipDelay.Value = this._tmpTooltipDelay.ToString();

    //    XTintPrimary.Value = UIManager.TintPrimary.PackedValue.ToString("x");
    //    XTintSecondary.Value = UIManager.TintSecondary.PackedValue.ToString("x");
    //}
    internal override void Cancel()
    {
        UIManager.TintPrimary = this._prevPrimary;
        UIManager.TintSecondary = this._prevSecondary;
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

    internal override string Name => "Interface";
}
