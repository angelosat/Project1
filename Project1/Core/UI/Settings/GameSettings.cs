using Project1.Core.Input;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Xml.Linq;

namespace Project1.Core.UI.Settings;

abstract class GameSettings
{
    static XElement _xmlNodeSettings;

    protected void MarkDirty()
    {
        this.IsDirty = true;
    }

    protected abstract void SetDefaults();

    internal abstract void Apply();

    internal virtual void Apply(Action onApplied)
    {
        this.Apply();
        onApplied();
    }

    internal abstract void Cancel();

    internal static void Init()
    {
        HotkeyManager.Import();
    }

    internal void MarkClean()
    {
        this.IsDirty = false;
    }

    internal void ResetToDefaults()
    {
        this.SetDefaults();
        this.MarkDirty();
    }

    internal abstract GroupBox Gui { get; }

    internal bool IsDirty { get; private set; }

    internal abstract string Name { get; }

    public static XElement XmlNodeSettings => _xmlNodeSettings ??= Engine.XmlNodeSettings.GetOrCreateElement("Settings");
}
