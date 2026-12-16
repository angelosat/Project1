using Project1.Core.UI.Settings;
using Project1.Framework.Events;
using Project1.Framework.Helpers;
using Project1.Framework.Input;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Project1.Core.Input;

class HotkeySettings : GameSettings
{
    static readonly HashSet<Hotkey> Hotkeys = [];
    internal override GroupBox Gui => field ??= this.CreateGui();
    readonly Lazy<WindowInputKey> EnterKeyGui = new();
    internal override string Name => "Hotkeys";

    public static IHotkey RegisterHotkey(HotkeyCategory context, string label, Action action, System.Windows.Forms.Keys key1 = System.Windows.Forms.Keys.None, System.Windows.Forms.Keys key2 = System.Windows.Forms.Keys.None)
    {
        return RegisterHotkey(context, label, action, null, key1, key2);
    }
    public static IHotkey RegisterHotkey(HotkeyCategory context, string label, Action actionPress, Action? actionRelease, System.Windows.Forms.Keys key1 = System.Windows.Forms.Keys.None, System.Windows.Forms.Keys key2 = System.Windows.Forms.Keys.None)
    {
        var hotkey = new Hotkey(context, label, actionPress, actionRelease, key1, key2);
        HandleConflicts(hotkey, false);
        Hotkeys.Add(hotkey);
        return hotkey;
    }
    
    static void HandleConflicts(Hotkey newHotkey, bool overwrite)
    {
        foreach (var hotkey in Hotkeys)
        {
            if (hotkey == newHotkey ||
                hotkey.Context != newHotkey.Context)
                continue;

            if (newHotkey.Binding.Key1 != System.Windows.Forms.Keys.None)
            {
                if (hotkey.Binding.Key1 == newHotkey.Binding.Key1)
                {
                    if (overwrite)
                        hotkey.Binding.Key1 = System.Windows.Forms.Keys.None;
                    else
                        newHotkey.Binding.Key1 = System.Windows.Forms.Keys.None;
                }

                if (hotkey.Binding.Key2 == newHotkey.Binding.Key1)
                {
                    if (overwrite)
                        hotkey.Binding.Key2 = System.Windows.Forms.Keys.None;
                    else
                        newHotkey.Binding.Key1 = System.Windows.Forms.Keys.None;
                }
            }

            if (newHotkey.Binding.Key2 != System.Windows.Forms.Keys.None)
            {
                if (hotkey.Binding.Key1 == newHotkey.Binding.Key2)
                {
                    if (overwrite)
                        hotkey.Binding.Key1 = System.Windows.Forms.Keys.None;
                    else
                        newHotkey.Binding.Key2 = System.Windows.Forms.Keys.None;
                }

                if (hotkey.Binding.Key2 == newHotkey.Binding.Key2)
                {
                    if (overwrite)
                        hotkey.Binding.Key2 = System.Windows.Forms.Keys.None;
                    else
                        newHotkey.Binding.Key2 = System.Windows.Forms.Keys.None;
                }
            }
        }
    }
    public static bool PerformHotkey(System.Windows.Forms.Keys key, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.Binding.ShortcutKeys.Contains(key)) is not Hotkey hotkey)
            return false;
        hotkey.ActionPress();
        return true;
    }
    /// <summary>
    /// Sets KeyEventArgs.Handled to true if hotkey was performed
    /// </summary>
    /// <param name="e"></param>
    /// <param name="context"></param>
    public static void PerformHotkey(System.Windows.Forms.KeyEventArgs e, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.Binding.ShortcutKeys.Contains(e.KeyCode)) is not Hotkey hotkey)
            return;
        hotkey.ActionPress();
        e.Handled = true;
    }
    public static bool Press(System.Windows.Forms.Keys key, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.Binding.ShortcutKeys.Contains(key)) is Hotkey hotkey && !hotkey.Pressed)
        {
            hotkey.Pressed = true;
            hotkey.ActionPress();
            return true;
        }
        return false;
    }
    public static bool Release(System.Windows.Forms.Keys key, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.Binding.ShortcutKeys.Contains(key)) is Hotkey hotkey && hotkey.Pressed)
        {
            hotkey.Pressed = false;
            hotkey.ActionRelease?.Invoke();

            return true;
        }
        return false;
    }
    internal override void Apply()
    {
        foreach (var hk in Hotkeys)
            hk.Apply();
        Export();
    }
    internal override void Cancel()
    {
        foreach (var hk in Hotkeys)
            hk.Undo();
    }
    GroupBox CreateGui()
    {
        var box = new GroupBox() { Name = "Hotkeys" };
        var byContext = Hotkeys.GroupBy(h => h.Context);
        box.AddControlsVertically(1, [.. byContext.Select(cat =>
            new TableScrollableCompact<Hotkey>(true)
                .AddColumn(null, cat.Key.Name, 192, h => new LabelNew(h.Label))// h.Label.ToLabel())
                //.AddColumn(null, "Primary", 64, h => new Label(() => $"{h.Key1.Label}", () => editHotkey(h, 0)))
                //.AddColumn(null, "Secondary", 64, h => new Label(() => $"{h.Key2.Label}", () => editHotkey(h, 1)))
                .AddColumn(null, "Primary", 64,
    h => new LabelNew(() => $"{h.Binding.Key1.Label}", () => editHotkey(h, 0)).InvalidateOn(h.Binding))
.AddColumn(null, "Secondary", 64,
    h => new LabelNew(() => $"{h.Binding.Key2.Label}", () => editHotkey(h, 1)).InvalidateOn(h.Binding))
                .AddItems(cat))]);
        box.Validate(true);
        return box;
        //static void setHotkey(Hotkey hotkey, int keyIndex, System.Windows.Forms.Keys key)
        //{
        //    hotkey._keys[keyIndex] = key;
        //    HandleConflicts(hotkey, true);
        //}

        void editHotkey(Hotkey h, int index)
        {
            this.EnterKeyGui.Value.EditHotkey(
                h.Label,
                key => setHotkey(h, index, key));
        }
    }
    static void setHotkey(Hotkey hotkey, int keyIndex, System.Windows.Forms.Keys key)
    {
        hotkey.Binding.SetKey(keyIndex, key);
        HandleConflicts(hotkey, true);
    }
    static void Export()
    {
        var config = Engine.Config;
        var byContext = Hotkeys.GroupBy(h => h.Context);
        var rootNode = XmlNodeSettings.GetOrCreateElement("Hotkeys");
        foreach(var context in byContext)
        {
            var contextNode = rootNode.GetOrCreateElement(context.Key.Name);
            var childrenByLabel = contextNode.Elements().ToDictionary(x => x.Attribute("Label")!.Value, x => x);
            foreach (var key in context)
            {
                if(!childrenByLabel.TryGetValue(key.Label, out var keynode))
                {
                    keynode = new System.Xml.Linq.XElement("Hotkey");
                    contextNode.Add(keynode);
                }
                keynode.SetAttributeValue("Label", key.Label);
                key.XWrite(keynode);
            }
        }
    }
    public static void Import()
    {
        var config = Engine.Config;
        var rootNode = XmlNodeSettings.GetOrCreateElement("Hotkeys");
        var hotkeyNodes = rootNode.Descendants("Hotkey");
        var byLabel = Hotkeys.ToDictionary(h => h.Label, h => h);
        foreach(var hkn in hotkeyNodes)
        {
            var label = hkn.Attribute("Label")!.Value;
            if (byLabel.TryGetValue(label, out var hotkey))
                hotkey.XRead(hkn);
        }
    }

    protected override void SetDefaults()
    {
        throw new NotImplementedException();
    }

    
    class WindowInputKey : Panel
    {
        string ActionLabel;
        Action<System.Windows.Forms.Keys> CallBack;

        public WindowInputKey()
        {
            this.Width = 256;
            this.Height = 64;
            this.Color = UIManager.TintPrimary;
            var label = new Label(() => $"Rebind key for: [{this.ActionLabel}]") { AutoSize = true };
            var boxLabels = new GroupBox(this.Width - 2 * this.Padding, UIManager.DefaultLabelHeight * 2);
            boxLabels.AddControlsVertically(0, Alignment.Horizontal.Center,
                label,
                new Label("ESC to unbind")
                );
            this.AddControls(boxLabels, IconButton.CreateCloseButtonNew());
            boxLabels.AnchorToParentCenter();
        }

        public override void HandleKeyDown(System.Windows.Forms.KeyEventArgs e)
        {
            var key = e.KeyCode;
            this.CallBack(key == System.Windows.Forms.Keys.Escape ? 0 : key);
            this.Hide();
        }
        public void EditHotkey(string actionLabel, Action<System.Windows.Forms.Keys> callBack)
        {
            this.ActionLabel = actionLabel;
            this.CallBack = callBack;
            this.ShowDialog();
        }
    }
}

