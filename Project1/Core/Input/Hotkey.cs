using Project1.Framework.Events;
using Project1.Framework.Input;
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml.Linq;

namespace Project1.Core.Input;

public sealed class HotkeyBinding : ChangeNotifier
{
    readonly Keys[] _keysDefault = new Keys[2];
    internal void SetDefaults()
    {
        this._keysDefault[0] = this._keys[0];
        this._keysDefault[1] = this._keys[1];
    }
    internal void ResetToDefaults()
    {
        this.Key1 = this._keysDefault[0];
        this.Key2 = this._keysDefault[1];
    }
    //readonly Keys[] _keysPrevious = new Keys[2];
    readonly Keys[] _keys = new Keys[2];
    readonly Keys[] _keysApplied = new Keys[2];
    //public Keys[] ShortcutKeys => this._keysApplied;
    public Keys[] ShortcutKeys => this._keys;

    public Keys Key1
    {
        get => this._keys[0];
        set
        {
            this._keys[0] = value;
            this.Notify();
        }
    }

    public Keys Key2
    {
        get => this._keys[1];
        set
        {
            this._keys[1] = value;
            this.Notify();
        }
    }

    public void SetKey(int index, Keys key)
    {
        if (index == 0)
            this.Key1 = key;
        else if (index == 1)
            this.Key2 = key;
        else
            throw new ArgumentOutOfRangeException(nameof(index));
    }

    internal void Apply()
    {
        this._keysApplied[0] = this._keys[0];
        this._keysApplied[1] = this._keys[1];
    }

    internal void Undo()
    {
        this.Key1 = this._keysApplied[0];
        this.Key2 = this._keysApplied[1];
    }
}
public sealed class Hotkey : ChangeNotifier, IHotkey
{
    readonly HashSet<Keys> _pressedKeys = [];

    public bool Pressed => this._pressedKeys.Count > 0;

    internal void Press(Keys key)
    {
        if (this._pressedKeys.Add(key) && this._pressedKeys.Count == 1)
            this.ActionPress();
    }

    internal void Release(Keys key)
    {
        if (this._pressedKeys.Remove(key) && this._pressedKeys.Count == 0)
            this.ActionRelease?.Invoke();
    }

    public readonly Action ActionPress, ActionRelease;

    public readonly string Label;

    public readonly HotkeyCategory Context;


    public readonly HotkeyBinding Binding = new();

    public System.Windows.Forms.Keys[] ShortcutKeys => this.Binding.ShortcutKeys;
    public Hotkey(HotkeyCategory context, string label, Action actionPress, Action actionRelease, Keys key1 = Keys.None, Keys key2 = Keys.None)
    {
        this.Context = context;
        this.Label = label;
        this.ActionPress = actionPress;
        this.ActionRelease = actionRelease;
        this.Binding.Key1 = key1;
        this.Binding.Key2 = key2;
        this.Binding.Apply();
    }
    public string GetLabel()
    {
        Keys key1 = this.ShortcutKeys[0];
        Keys key2 = this.ShortcutKeys[1];

        if (key2 != Keys.None)
        {
            if (key1 != Keys.None)
                return $"{key1}, {key2}";

            return key2.ToString();
        }

        return key1 != Keys.None ? key1.ToString() : "";
    }
    internal void Apply()
    {
        this.Binding.Apply();
    }

    internal void Undo()
    {
        this.Binding.Undo();
    }
    public bool Contains(System.Windows.Forms.Keys key)
    {
        return this.Binding.ShortcutKeys.Contains(key);
    }
    public override string ToString()
    {
        return $"Hotkey:{this.Label}";
    }

    internal void XWrite(XElement node)
    {
        node.SetAttributeValue("Key1", this.Binding.Key1);
        node.SetAttributeValue("Key2", this.Binding.Key2);
    }
    //internal void XRead(XElement node)
    //{
    //    if (Enum.TryParse(node.Attribute("Key1").Value, out Keys v1))
    //        this.Binding.Key1 = v1;
    //    if (Enum.TryParse(node.Attribute("Key2").Value, out Keys v2))
    //        this.Binding.Key2 = v2;
    //}
    internal void XRead(XElement node)
    {
        if (Enum.TryParse((string?)node.Attribute("Key1"), out Keys v1))
            this.Binding.Key1 = v1;

        if (Enum.TryParse((string?)node.Attribute("Key2"), out Keys v2))
            this.Binding.Key2 = v2;
    }
}

