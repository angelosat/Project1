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

class HotkeyManager : GameSettings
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
        if (newHotkey.Key1 == System.Windows.Forms.Keys.None && newHotkey.Key2 == System.Windows.Forms.Keys.None)
            return;
        foreach (var h in Hotkeys.Where(hk => hk.Context == newHotkey.Context))
        {
            if (h == newHotkey)
                continue;
            if (newHotkey.Key1 != 0)
            {
                if (h.ShortcutKeys[0] == newHotkey.Key1)
                {
                    if (!overwrite)
                        newHotkey.Key1 = 0;
                    else
                        h.Key1 = 0;
                    return;
                }
                else if (h.ShortcutKeys[1] == newHotkey.Key1)
                {
                    if (!overwrite)
                        newHotkey.Key1 = 0;
                    else
                        h.Key2 = 0;
                    return;
                }
            }
            if (newHotkey.Key2 != 0)
            {
                if (h.ShortcutKeys[0] == newHotkey.Key2)
                {
                    if (!overwrite)
                        newHotkey.Key2 = 0;
                    else
                        h.Key1 = 0;
                    return;
                }
                else if (h.ShortcutKeys[1] == newHotkey.Key2)
                {
                    if (!overwrite)
                        newHotkey.Key2 = 0;
                    else
                        h.Key2 = 0;
                    return;
                }
            }
        }
    }

    public static bool PerformHotkey(System.Windows.Forms.Keys key, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.ShortcutKeys.Contains(key)) is not Hotkey hotkey)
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
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.ShortcutKeys.Contains(e.KeyCode)) is not Hotkey hotkey)
            return;
        hotkey.ActionPress();
        e.Handled = true;
    }
    public static bool Press(System.Windows.Forms.Keys key, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.ShortcutKeys.Contains(key)) is Hotkey hotkey && !hotkey.Pressed)
        {
            hotkey.Pressed = true;
            hotkey.ActionPress();
            return true;
        }
        return false;
    }
    public static bool Release(System.Windows.Forms.Keys key, HotkeyCategory context)
    {
        if (Hotkeys.FirstOrDefault(h => h.Context == context && h.ShortcutKeys.Contains(key)) is Hotkey hotkey && hotkey.Pressed)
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
                .AddColumn(null, "Primary", 64, h => new LabelNew(() => $"{h.Key1.Label}", () => editHotkey(h, 0)).InvalidateOn(h))
                .AddColumn(null, "Secondary", 64, h => new LabelNew(() => $"{h.Key2.Label}", () => editHotkey(h, 1)).InvalidateOn(h))
                .AddItems(cat))]);
        box.Validate(true);
        return box;
        static void setHotkey(Hotkey hotkey, int keyIndex, System.Windows.Forms.Keys key)
        {
            hotkey._keys[keyIndex] = key;
            HandleConflicts(hotkey, true);
        }

        void editHotkey(Hotkey h, int index)
        {
            this.EnterKeyGui.Value.EditHotkey(h.Label, key => setHotkey(h, index, key));
        }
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

    public sealed class Hotkey : ChangeNotifier, IHotkey
    {
        public bool Pressed;

        public readonly Action ActionPress, ActionRelease;

        public readonly string Label;

        public readonly HotkeyCategory Context;

        public readonly System.Windows.Forms.Keys[] _keys = new System.Windows.Forms.Keys[2];
        public readonly System.Windows.Forms.Keys[] _keysPrevious = new System.Windows.Forms.Keys[2];

        public System.Windows.Forms.Keys[] ShortcutKeys => this._keys;

        public System.Windows.Forms.Keys Key1
        {
            get => this._keys[0];
            set
            {
                this._keys[0] = value;
                this.Notify();
            }
        }

        public System.Windows.Forms.Keys Key2
        {
            get => this._keys[1];
            set
            {
                this._keys[1] = value;
                this.Notify();
            }
        }

        public Hotkey()
        {

        }
        public Hotkey(HotkeyCategory context, string label, Action action, System.Windows.Forms.Keys key1 = System.Windows.Forms.Keys.None, System.Windows.Forms.Keys key2 = System.Windows.Forms.Keys.None)
            : this(context, label, action, delegate { }, key1, key2)
        {
        }
        public Hotkey(HotkeyCategory context, string label, Action actionPress, Action actionRelease, System.Windows.Forms.Keys key1 = System.Windows.Forms.Keys.None, System.Windows.Forms.Keys key2 = System.Windows.Forms.Keys.None)
        {
            this.Context = context;
            this.Label = label;
            this.ActionPress = actionPress;
            this.ActionRelease = actionRelease;
            this.Key1 = key1;
            this.Key2 = key2;
            this.Apply();
        }
        public string GetLabel()
        {
            if (this.Key2 != 0)
            {
                if (this.Key1 != 0)
                    return $"{this.Key1}, {this.Key2}";
                else
                    return this.Key2.ToString();
            }
            else if (this.Key1 != 0)
                return this.Key1.ToString();
            return "";
        }
        public bool Contains(System.Windows.Forms.Keys key)
        {
            return this._keys[0] == key || this._keys[1] == key;
        }
        public override string ToString()
        {
            return $"Hotkey:{this.Label}";
        }
        internal void Apply()
        {
            this._keysPrevious[0] = this._keys[0];
            this._keysPrevious[1] = this._keys[1];
        }
        internal void Undo()
        {
            this._keys[0] = this._keysPrevious[0];
            this._keys[1] = this._keysPrevious[1];
        }
        internal void XWrite(XElement node)
        {
            node.SetAttributeValue("Key1", this.Key1);
            node.SetAttributeValue("Key2", this.Key2);
        }
        internal void XRead(XElement node)
        {
            if (Enum.TryParse(node.Attribute("Key1").Value, out System.Windows.Forms.Keys v1))
                this.Key1 = v1;
            if (Enum.TryParse(node.Attribute("Key2").Value, out System.Windows.Forms.Keys v2))
                this.Key2 = v2;
        }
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
