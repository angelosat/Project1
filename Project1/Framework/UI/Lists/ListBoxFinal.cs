using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Project1.Framework.UI;

public class ListBoxFinal<TObject>(Func<TObject, Control> controlFactory, int spacing = 1)
    : ListBoxFinal<TObject, Control>(controlFactory, spacing);

public class ListBoxFinal<TObject, TControl>(Func<TObject, TControl> controlFactory, int spacing = 1)
    : GroupBox, IListSearchable<TObject> where TControl : Control
{
    Func<TObject, bool>? ActiveFilter;
    readonly List<TControl> AllItems = [];
    readonly Func<TObject, TControl> ControlFactory = controlFactory;
    public Action<TObject> ItemChangedFunc = item => { };
    Control? SelectedControl;
    public int Spacing = spacing;

    public int Count => this.AllItems.Count;
    public bool HasSelectedItem => this.SelectedControl != null;
    public IReadOnlyList<Control> Items => this.AllItems;
    public IEnumerable<TObject> List => this.AllItems.Select(c => (TObject)c.Tag);
    public TObject SelectedItem { get { return this.SelectedControl == null ? default : (TObject)this.SelectedControl.Tag; } }

    public ListBoxFinal<TObject, TControl> AddItems(IEnumerable<TObject> items)
    {
        return this.AddItems([.. items]);
    }
    public ListBoxFinal<TObject, TControl> AddItems(params TObject[] items)
    {
        if (items == null || items.Length == 0)
            return this;

        var newControls = items.Select(item =>
        {
            var control = this.ControlFactory(item);
            control.Tag = item;

            if (item is ITooltippable tooltippable)
                control.TooltipTargetFunc = () => tooltippable;

            this.AllItems.Add(control);

            return control;
        })
        .Where(c => this.ActiveFilter == null || this.ActiveFilter((TObject)c.Tag))
        .ToArray();

        this.AddControls(newControls);
        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);

        return this;
    }
    public ListBoxFinal<TObject, TControl> Clear()
    {
        this.Controls.Clear();
        this.AllItems.Clear();
        this.SelectedControl = null;
        this.ActiveFilter = null;
        return this;
    }
    public void Filter(Func<TObject, bool> filter)
    {
        this.ActiveFilter = filter;

        this.Controls.Clear();

        var visibleControls = filter == null
            ? this.AllItems
            : [.. this.AllItems.Where(c => filter((TObject)c.Tag))];

        this.AddControls([.. visibleControls]);
        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
    }
    public int IndexOf(TObject item)
    {
        return this.AllItems.FindIndex(c => Equals(c.Tag, item));
    }
    public ListBoxFinal<TObject, TControl> InsertItems(
    int index,
    IEnumerable<TObject> items)
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));

        if (index < 0 || index > this.AllItems.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        var controls = items.Select(this.CreateItemControl).ToArray();

        this.AllItems.InsertRange(index, controls);
        this.RebuildVisibleItems();

        return this;
    }
    public Control Move(TObject item, int index)
    {
        int currentIndex = this.IndexOf(item);

        if (currentIndex < 0)
            return null;

        if (index < 0 || index >= this.AllItems.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        if (currentIndex == index)
            return this.AllItems[currentIndex];

        var control = this.AllItems[currentIndex];

        // Remember which controls are currently visible.
        var visibleControls = this.Controls.ToList();

        // Reorder the complete collection.
        this.AllItems.RemoveAt(currentIndex);
        this.AllItems.Insert(index, control);

        // Reorder only the controls that were already visible.
        this.Controls.Clear();

        var visibleSet = visibleControls.ToHashSet();

        var reorderedVisibleControls = this.AllItems
            .Where(visibleSet.Contains)
            .ToArray();

        this.Controls.Clear();
        this.AddControls(reorderedVisibleControls);
        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
        return control;
    }
    public ListBoxFinal<TObject, TControl> MoveAt(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= this.AllItems.Count)
            throw new ArgumentOutOfRangeException(nameof(oldIndex));

        if (newIndex < 0 || newIndex >= this.AllItems.Count)
            throw new ArgumentOutOfRangeException(nameof(newIndex));

        if (oldIndex == newIndex)
            return this;

        var control = this.AllItems[oldIndex];

        this.AllItems.RemoveAt(oldIndex);
        this.AllItems.Insert(newIndex, control);

        this.RebuildVisibleItems();

        return this;
    }
    public ListBoxFinal<TObject, TControl> RemoveItems(params TObject[] items)
    {
        return this.RemoveItems((IEnumerable<TObject>)items);
    }
    public ListBoxFinal<TObject, TControl> RemoveItems(IEnumerable<TObject> items)
    {
        bool changed = false;

        foreach (var item in items.ToArray())
            changed |= this.RemoveItem(item);

        if (changed)
            //this.Controls.AlignVertically(this.Spacing);
            this.AlignVertically(this.Spacing);

        return this;
    }
    public ListBoxFinal<TObject, TControl> RemoveItemsAt(int index, int count)
    {
        if (index < 0 || count < 0 ||
            index > this.AllItems.Count - count)
            throw new ArgumentOutOfRangeException();

        if (count == 0)
            return this;

        var removed = this.AllItems.GetRange(index, count);

        if (removed.Contains(this.SelectedControl))
            this.SelectedControl = null;

        this.AllItems.RemoveRange(index, count);
        this.RebuildVisibleItems();

        return this;
    }
    public ListBoxFinal<TObject, TControl> RemoveWhere(Func<TObject, bool> predicate)
    {
        var itemsToRemove = this.AllItems
            .Select(c => (TObject)c.Tag)
            .Where(predicate)
            .ToArray();

        return this.RemoveItems(itemsToRemove);
    }
    public ListBoxFinal<TObject, TControl> ReplaceItemsAt(
        int index,
        int count,
        IEnumerable<TObject> items)
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));

        if (index < 0 || count < 0 ||
            index > this.AllItems.Count - count)
            throw new ArgumentOutOfRangeException();

        var newControls = items.Select(this.CreateItemControl).ToArray();
        var removed = this.AllItems.GetRange(index, count);

        if (removed.Contains(this.SelectedControl))
            this.SelectedControl = null;

        this.AllItems.RemoveRange(index, count);
        this.AllItems.InsertRange(index, newControls);

        this.RebuildVisibleItems();

        return this;
    }
    public ListBoxFinal<TObject, TControl> ResetItems(IEnumerable<TObject> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var selectedItem = this.SelectedItem;

        this.AllItems.Clear();
        this.AllItems.AddRange(items.Select(this.CreateItemControl));

        this.SelectedControl = null;
        this.RebuildVisibleItems();

        if (selectedItem is not null)
            this.SelectItem(selectedItem);
        Debug.WriteLine($"ResetItems: Items={this.AllItems.Count}, Controls={this.Controls.Count}");
        return this;
    }
    public bool SelectItem(TObject obj)
    {
        this.SelectedControl = this.AllItems.FirstOrDefault(i => Equals(i.Tag, obj));
        return this.SelectedControl != null;
    }

    internal TControl GetControlFor(TObject item)
    {
        return this.AllItems.FirstOrDefault(c => Equals(c.Tag, item));
    }
    internal TControl GetVisibleControlAt(int index)
    {
        return this.Controls[index] as TControl;
    }

    TControl CreateItemControl(TObject item)
    {
        var control = this.ControlFactory(item);
        control.Tag = item;

        if (item is ITooltippable tooltippable)
            control.TooltipTargetFunc = () => tooltippable;

        return control;
    }
    void RebuildVisibleItems()
    {
        this.Controls.Clear();

        var visibleItems = this.AllItems
            .Where(c => this.ActiveFilter == null ||
                        this.ActiveFilter((TObject)c.Tag))
            .ToArray();

        this.AddControls(visibleItems);
        //this.AlignVertically();// this.Spacing);
        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
        Debug.WriteLine($"RebuildVisibleItems: Items={this.AllItems.Count}, Controls={this.Controls.Count}");
        Debug.WriteLine(string.Join(", ", this.Controls.Select(c => $"{c.GetType().Name}: {c.ScreenLocation}")));
    }
    bool RemoveItem(TObject item)
    {
        if (item is null)
            return false;

        int index = this.AllItems.FindIndex(c => Equals(c.Tag, item));

        if (index < 0)
            return false;

        var control = this.AllItems[index];
        this.AllItems.RemoveAt(index);

        this.Controls.Remove(control);

        if (this.SelectedControl == control)
            this.SelectedControl = null;

        return true;
    }

    public TControl this[int index] => this.AllItems[index];
}


//using System;
//using System.Collections.Generic;
//using System.Diagnostics;
//using System.Linq;

//namespace Project1.Framework.UI;

//public class ListBoxFinal<TObject>(Func<TObject, Control> controlFactory, int spacing = 1)
//    : GroupBox, IListSearchable<TObject>
//{
//    Func<TObject, bool>? ActiveFilter;
//    readonly List<Control> AllItems = [];
//    readonly Func<TObject, Control> ControlFactory = controlFactory;
//    public Action<TObject> ItemChangedFunc = item => { };
//    Control? SelectedControl;
//    public int Spacing = spacing;

//    public int Count => this.AllItems.Count;
//    public bool HasSelectedItem => this.SelectedControl != null;
//    public IReadOnlyList<Control> Items => this.AllItems;
//    public IEnumerable<TObject> List => this.AllItems.Select(c => (TObject)c.Tag);
//    public TObject SelectedItem { get { return this.SelectedControl == null ? default : (TObject)this.SelectedControl.Tag; } }

//    public ListBoxFinal<TObject> AddItems(IEnumerable<TObject> items)
//    {
//        return this.AddItems([.. items]);
//    }
//    public ListBoxFinal<TObject> AddItems(params TObject[] items)
//    {
//        if (items == null || items.Length == 0)
//            return this;

//        var newControls = items.Select(item =>
//        {
//            var control = this.ControlFactory(item);
//            control.Tag = item;

//            if (item is ITooltippable tooltippable)
//                control.TooltipTargetFunc = () => tooltippable;

//            this.AllItems.Add(control);

//            return control;
//        })
//        .Where(c => this.ActiveFilter == null || this.ActiveFilter((TObject)c.Tag))
//        .ToArray();

//        this.AddControls(newControls);
//        //this.Controls.AlignVertically(this.Spacing);
//        this.AlignVertically(this.Spacing);

//        return this;
//    }
//    public ListBoxFinal<TObject> Clear()
//    {
//        this.Controls.Clear();
//        this.AllItems.Clear();
//        this.SelectedControl = null;
//        this.ActiveFilter = null;
//        return this;
//    }
//    public void Filter(Func<TObject, bool> filter)
//    {
//        this.ActiveFilter = filter;

//        this.Controls.Clear();

//        var visibleControls = filter == null
//            ? this.AllItems
//            : [.. this.AllItems.Where(c => filter((TObject)c.Tag))];

//        this.AddControls([.. visibleControls]);
//        //this.Controls.AlignVertically(this.Spacing);
//        this.AlignVertically(this.Spacing);
//    }
//    public int IndexOf(TObject item)
//    {
//        return this.AllItems.FindIndex(c => Equals(c.Tag, item));
//    }
//    public ListBoxFinal<TObject> InsertItems(
//    int index,
//    IEnumerable<TObject> items)
//    {
//        if (items == null)
//            throw new ArgumentNullException(nameof(items));

//        if (index < 0 || index > this.AllItems.Count)
//            throw new ArgumentOutOfRangeException(nameof(index));

//        var controls = items.Select(this.CreateItemControl).ToArray();

//        this.AllItems.InsertRange(index, controls);
//        this.RebuildVisibleItems();

//        return this;
//    }
//    public Control Move(TObject item, int index)
//    {
//        int currentIndex = this.IndexOf(item);

//        if (currentIndex < 0)
//            return null;

//        if (index < 0 || index >= this.AllItems.Count)
//            throw new ArgumentOutOfRangeException(nameof(index));

//        if (currentIndex == index)
//            return this.AllItems[currentIndex];

//        var control = this.AllItems[currentIndex];

//        // Remember which controls are currently visible.
//        var visibleControls = this.Controls.ToList();

//        // Reorder the complete collection.
//        this.AllItems.RemoveAt(currentIndex);
//        this.AllItems.Insert(index, control);

//        // Reorder only the controls that were already visible.
//        this.Controls.Clear();

//        var visibleSet = visibleControls.ToHashSet();

//        var reorderedVisibleControls = this.AllItems
//            .Where(visibleSet.Contains)
//            .ToArray();

//        this.Controls.Clear();
//        this.AddControls(reorderedVisibleControls);
//        //this.Controls.AlignVertically(this.Spacing);
//        this.AlignVertically(this.Spacing);
//        return control;
//    }
//    public ListBoxFinal<TObject> MoveAt(int oldIndex, int newIndex)
//    {
//        if (oldIndex < 0 || oldIndex >= this.AllItems.Count)
//            throw new ArgumentOutOfRangeException(nameof(oldIndex));

//        if (newIndex < 0 || newIndex >= this.AllItems.Count)
//            throw new ArgumentOutOfRangeException(nameof(newIndex));

//        if (oldIndex == newIndex)
//            return this;

//        var control = this.AllItems[oldIndex];

//        this.AllItems.RemoveAt(oldIndex);
//        this.AllItems.Insert(newIndex, control);

//        this.RebuildVisibleItems();

//        return this;
//    }
//    public ListBoxFinal<TObject> RemoveItems(params TObject[] items)
//    {
//        return this.RemoveItems((IEnumerable<TObject>)items);
//    }
//    public ListBoxFinal<TObject> RemoveItems(IEnumerable<TObject> items)
//    {
//        bool changed = false;

//        foreach (var item in items.ToArray())
//            changed |= this.RemoveItem(item);

//        if (changed)
//            //this.Controls.AlignVertically(this.Spacing);
//            this.AlignVertically(this.Spacing);

//        return this;
//    }
//    public ListBoxFinal<TObject> RemoveItemsAt(int index, int count)
//    {
//        if (index < 0 || count < 0 ||
//            index > this.AllItems.Count - count)
//            throw new ArgumentOutOfRangeException();

//        if (count == 0)
//            return this;

//        var removed = this.AllItems.GetRange(index, count);

//        if (removed.Contains(this.SelectedControl))
//            this.SelectedControl = null;

//        this.AllItems.RemoveRange(index, count);
//        this.RebuildVisibleItems();

//        return this;
//    }
//    public ListBoxFinal<TObject> RemoveWhere(Func<TObject, bool> predicate)
//    {
//        var itemsToRemove = this.AllItems
//            .Select(c => (TObject)c.Tag)
//            .Where(predicate)
//            .ToArray();

//        return this.RemoveItems(itemsToRemove);
//    }
//    public ListBoxFinal<TObject> ReplaceItemsAt(
//        int index,
//        int count,
//        IEnumerable<TObject> items)
//    {
//        if (items == null)
//            throw new ArgumentNullException(nameof(items));

//        if (index < 0 || count < 0 ||
//            index > this.AllItems.Count - count)
//            throw new ArgumentOutOfRangeException();

//        var newControls = items.Select(this.CreateItemControl).ToArray();
//        var removed = this.AllItems.GetRange(index, count);

//        if (removed.Contains(this.SelectedControl))
//            this.SelectedControl = null;

//        this.AllItems.RemoveRange(index, count);
//        this.AllItems.InsertRange(index, newControls);

//        this.RebuildVisibleItems();

//        return this;
//    }
//    public ListBoxFinal<TObject> ResetItems(IEnumerable<TObject> items)
//    {
//        ArgumentNullException.ThrowIfNull(items);

//        var selectedItem = this.SelectedItem;

//        this.AllItems.Clear();
//        this.AllItems.AddRange(items.Select(this.CreateItemControl));

//        this.SelectedControl = null;
//        this.RebuildVisibleItems();

//        if (selectedItem is not null)
//            this.SelectItem(selectedItem);
//        Debug.WriteLine($"ResetItems: Items={this.AllItems.Count}, Controls={this.Controls.Count}");
//        return this;
//    }
//    public bool SelectItem(TObject obj)
//    {
//        this.SelectedControl = this.AllItems.FirstOrDefault(i => Equals(i.Tag, obj));
//        return this.SelectedControl != null;
//    }

//    internal Control GetControlFor(TObject item)
//    {
//        return this.AllItems.FirstOrDefault(c => Equals(c.Tag, item));
//    }
//    internal Control GetVisibleControlAt(int index)
//    {
//        return this.Controls[index];
//    }

//    Control CreateItemControl(TObject item)
//    {
//        var control = this.ControlFactory(item);
//        control.Tag = item;

//        if (item is ITooltippable tooltippable)
//            control.TooltipTargetFunc = () => tooltippable;

//        return control;
//    }
//    void RebuildVisibleItems()
//    {
//        this.Controls.Clear();

//        var visibleItems = this.AllItems
//            .Where(c => this.ActiveFilter == null ||
//                        this.ActiveFilter((TObject)c.Tag))
//            .ToArray();

//        this.AddControls(visibleItems);
//        //this.AlignVertically();// this.Spacing);
//        //this.Controls.AlignVertically(this.Spacing);
//        this.AlignVertically(this.Spacing);
//        Debug.WriteLine($"RebuildVisibleItems: Items={this.AllItems.Count}, Controls={this.Controls.Count}");
//        Debug.WriteLine(string.Join(", ", this.Controls.Select(c => $"{c.GetType().Name}: {c.ScreenLocation}")));
//    }
//    bool RemoveItem(TObject item)
//    {
//        if (item is null)
//            return false;

//        int index = this.AllItems.FindIndex(c => Equals(c.Tag, item));

//        if (index < 0)
//            return false;

//        var control = this.AllItems[index];
//        this.AllItems.RemoveAt(index);

//        this.Controls.Remove(control);

//        if (this.SelectedControl == control)
//            this.SelectedControl = null;

//        return true;
//    }

//    public Control this[int index] => this.AllItems[index];
//}
