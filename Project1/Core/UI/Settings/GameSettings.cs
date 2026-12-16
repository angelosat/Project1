using Project1.Core.Input;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System;
using System.Xml.Linq;

namespace Project1.Core.UI.Settings;

abstract class GameSettings
{
    static XElement _xmlNodeSettings;

    internal event Action DirtyStateChanged;

    protected void MarkDirty()
    {
        if (this.IsDirty)
            return;

        this.IsDirty = true;
        this.DirtyStateChanged?.Invoke();
    }

    internal void MarkClean()
    {
        if (!this.IsDirty)
            return;

        this.IsDirty = false;
        this.DirtyStateChanged?.Invoke();
    }

    internal abstract void ResetToDefaults();

    internal abstract void Apply();

    internal virtual void Apply(Action onApplied)
    {
        this.Apply();
        onApplied();
    }

    internal abstract void Cancel();

    internal static void Init()
    {
        HotkeySettings.Import();
    }

    //internal void ResetToDefaults()
    //{
        //this.SetDefaults();
        //this.MarkDirty();
    //}

    internal abstract GroupBox Gui { get; }

    internal bool IsDirty { get; private set; }

    internal abstract string Name { get; }

    public static XElement XmlNodeSettings => _xmlNodeSettings ??= Engine.XmlNodeSettings.GetOrCreateElement("Settings");
}
