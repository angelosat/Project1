using Project1.Core.UI.Settings;
using Project1.Framework.Helpers;
using Project1.Framework.Input;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using GroupBox = Project1.Framework.UI.GroupBox;
using Label = Project1.Framework.UI.Label;
using MessageBox = Project1.Framework.UI.MessageBox;
using Panel = Project1.Framework.UI.Panel;

namespace Project1.Core.Input;

class HotkeySettings : GameSettings
{
    static readonly Dictionary<Keys, Hotkey> PressedHotkeys = [];
    static readonly HashSet<Hotkey> Hotkeys = [];
    internal override GroupBox Gui => field ??= this.CreateGui();
    readonly Lazy<WindowInputKey> EnterKeyGui = new();
    internal override string Name => "Hotkeys";

    public static IHotkey RegisterHotkey(HotkeyCategory context, string label, Action action, Keys key1 = Keys.None, Keys key2 = Keys.None)
    {
        return RegisterHotkey(context, label, action, null, key1, key2);
    }
    public static IHotkey RegisterHotkey(HotkeyCategory context, string label, Action actionPress, Action? actionRelease, Keys key1 = Keys.None, Keys key2 = Keys.None)
    {
        //var hotkey = new Hotkey(context, label, actionPress, actionRelease, key1, key2);
        //HandleConflicts(hotkey, false);
        //Hotkeys.Add(hotkey);
        var hotkey = new Hotkey(context, label, actionPress, actionRelease, key1, key2);
        HandleConflicts(hotkey, false);
        hotkey.Binding.SetDefaults();
        hotkey.Apply();
        Hotkeys.Add(hotkey);
        return hotkey;
    }
    static void HandleConflicts(Hotkey newHotkey, bool overwrite)
    {
        foreach (var hotkey in Hotkeys)
        {
            if (hotkey == newHotkey || hotkey.Context != newHotkey.Context)
                continue;

            Keys newKey1 = newHotkey.Binding.Key1;
            Keys newKey2 = newHotkey.Binding.Key2;

            if (overwrite)
            {
                if (Conflicts(hotkey.Binding.Key1, newKey1, newKey2))
                    hotkey.Binding.Key1 = Keys.None;

                if (Conflicts(hotkey.Binding.Key2, newKey1, newKey2))
                    hotkey.Binding.Key2 = Keys.None;
            }
            else
            {
                if (Conflicts(newKey1, hotkey.Binding.Key1, hotkey.Binding.Key2))
                    newHotkey.Binding.Key1 = Keys.None;

                if (Conflicts(newKey2, hotkey.Binding.Key1, hotkey.Binding.Key2))
                    newHotkey.Binding.Key2 = Keys.None;
            }
        }

        static bool Conflicts(Keys key, Keys otherKey1, Keys otherKey2)
        {
            return key != Keys.None &&
                (key == otherKey1 || key == otherKey2);
        }
    }
    public static bool PerformHotkey(Keys key, HotkeyCategory context)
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
    public static void PerformHotkey(KeyEventArgs e, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.Binding.ShortcutKeys.Contains(e.KeyCode)) is not Hotkey hotkey)
            return;
        hotkey.ActionPress();
        e.Handled = true;
    }
    //public static bool Press(Keys key, HotkeyCategory context)
    //{
    //    if (Hotkeys.FirstOrDefault(h => h.Context == context && h.Binding.ShortcutKeys.Contains(key)) is Hotkey hotkey && !hotkey.Pressed)
    //    {
    //        hotkey.Pressed = true;
    //        hotkey.ActionPress();
    //        return true;
    //    }
    //    return false;
    //}
    //public static bool Release(Keys key, HotkeyCategory context)
    //{
    //    if (Hotkeys.FirstOrDefault(h => h.Context == context && h.Binding.ShortcutKeys.Contains(key)) is Hotkey hotkey && hotkey.Pressed)
    //    {
    //        hotkey.Pressed = false;
    //        hotkey.ActionRelease?.Invoke();

    //        return true;
    //    }
    //    return false;
    //}
    public static bool Press(Keys key, HotkeyCategory context)
    {
        if (PressedHotkeys.ContainsKey(key))
            return true;

        if (Hotkeys.FirstOrDefault(h =>
            h.Context == context && h.Binding.ShortcutKeys.Contains(key)) is not Hotkey hotkey)
            return false;

        PressedHotkeys.Add(key, hotkey);
        hotkey.Press(key);
        return true;
    }

    public static bool Release(Keys key)
    {
        if (!PressedHotkeys.TryGetValue(key, out var hotkey))
            return false;

        PressedHotkeys.Remove(key);
        hotkey.Release(key);
        return true;
    }
    internal override void Apply()
    {
        foreach (var hk in Hotkeys)
            hk.Apply();
        Export();
    }
    internal override void Cancel()
    {
        //foreach (var hk in Hotkeys)
        //    hk.Undo();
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
    //static void setHotkey(Hotkey hotkey, int keyIndex, Keys key)
    //{
    //    hotkey.Binding.SetKey(keyIndex, key);
    //    HandleConflicts(hotkey, true);
    //    Export();
    //    Engine.SaveConfig();
    //}
    static void setHotkey(Hotkey hotkey, int keyIndex, Keys key)
    {
        var conflicts = key == Keys.None
            ? []
            : Hotkeys
                .Where(h => h != hotkey &&
                            h.Context == hotkey.Context &&
                            (h.Binding.Key1 == key || h.Binding.Key2 == key))
                .ToArray();

        if (conflicts.Length == 0)
        {
            ApplyHotkey(hotkey, keyIndex, key, conflicts);
            return;
        }

        var conflictList = string.Join(
            Environment.NewLine,
            conflicts.Select(h => $"- {h.Label}"));

        new MessageBox(
            "Hotkey Conflict",
            $"'{key.Label}' is already assigned to:{Environment.NewLine}" +
            $"{conflictList}{Environment.NewLine}{Environment.NewLine}" +
            "Reassigning this key will remove it from those hotkeys. Continue?",
            new ContextAction(
                () => "Reassign",
                () => ApplyHotkey(hotkey, keyIndex, key, conflicts)),
            new ContextAction(
                () => "Cancel",
                () => { }))
            .ShowDialog();
    }

    static void ApplyHotkey(
        Hotkey hotkey,
        int keyIndex,
        Keys key,
        IEnumerable<Hotkey> conflicts)
    {
        foreach (var conflict in conflicts)
        {
            if (conflict.Binding.Key1 == key)
                conflict.Binding.Key1 = Keys.None;

            if (conflict.Binding.Key2 == key)
                conflict.Binding.Key2 = Keys.None;
        }

        hotkey.Binding.SetKey(keyIndex, key);

        Export();
        Engine.SaveConfig();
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
    //public static void Import()
    //{
    //    var config = Engine.Config;
    //    var rootNode = XmlNodeSettings.GetOrCreateElement("Hotkeys");
    //    var hotkeyNodes = rootNode.Descendants("Hotkey");
    //    var byLabel = Hotkeys.ToDictionary(h => h.Label, h => h);
    //    foreach(var hkn in hotkeyNodes)
    //    {
    //        var label = hkn.Attribute("Label")!.Value;
    //        if (byLabel.TryGetValue(label, out var hotkey))
    //            hotkey.XRead(hkn);
    //    }
    //}
    public static void Import()
    {
        var rootNode = XmlNodeSettings.GetOrCreateElement("Hotkeys");

        var byContext = Hotkeys
            .GroupBy(h => h.Context.Name)
            .ToDictionary(
                group => group.Key,
                group => group.ToDictionary(h => h.Label));

        foreach (var contextNode in rootNode.Elements())
        {
            if (!byContext.TryGetValue(contextNode.Name.LocalName, out var contextHotkeys))
                continue;

            foreach (var hkn in contextNode.Elements("Hotkey"))
            {
                var label = (string?)hkn.Attribute("Label");

                if (label != null && contextHotkeys.TryGetValue(label, out var hotkey))
                    hotkey.XRead(hkn);
            }
        }
    }
    internal override void ResetToDefaults()
    {
        foreach (var hotkey in Hotkeys)
        {
            hotkey.Binding.ResetToDefaults();
            HandleConflicts(hotkey, true);
        }

        Export();
        Engine.SaveConfig();
    }


    class WindowInputKey : Panel
    {
        string ActionLabel;
        Action<Keys> CallBack;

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

        public override void HandleKeyDown(KeyEventArgs e)
        {
            var key = e.KeyCode;
            this.CallBack(key == Keys.Escape ? 0 : key);
            this.Hide();
        }
        public void EditHotkey(string actionLabel, Action<Keys> callBack)
        {
            this.ActionLabel = actionLabel;
            this.CallBack = callBack;
            this.ShowDialog();
        }
    }
}

