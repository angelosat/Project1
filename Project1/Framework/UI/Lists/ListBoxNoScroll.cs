using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Framework.UI;

[Obsolete($"Use {nameof(ListBoxFinal<>)}")]
public class ListBoxNoScroll : GroupBox, IListSearchable
{
    Control SelectedControl;

    public List<Control> AllItems = [];// => this.Controls;

    public Action<IListable> ItemChangedFunc = item => { };
    public IEnumerable<IListable> List = new List<IListable>();
    public int Spacing = 1;

    public ListBoxNoScroll(int spacing = 1)
    {
        this.Spacing = spacing;
    }

    Control AddItem(IListable item)
    {
        var control = item.GetListControlGui();
        control.Tag = item;
        this.AddControlsBottomLeft(control);
        if (this.Controls.Count > 1) // HACK
            control.Location.Y += this.Spacing;
        this.AllItems.Add(control);
        return control;
    }
    //void RemoveItem(IListable item)
    //{
    //    if (item is null)
    //        return;
    //    var listControls = this.Controls;
    //    var removedItemIndex = listControls.FindIndex(c => c.Tag.Equals(item));
    //    var prevY = listControls[removedItemIndex].Location.Y;
    //    for (int i = removedItemIndex + 1; i < listControls.Count; i++)
    //    {
    //        var r = listControls[i];
    //        r.Location.Y = prevY;
    //        prevY = r.Bottom + Spacing;
    //    }
    //    this.AllItems.Remove(listControls[removedItemIndex]);
    //    listControls.RemoveAt(removedItemIndex);
    //}
    void RemoveItem(IListable item)
    {
        if (item is null)
            return;

        var index = this.AllItems.FindIndex(
            c => EqualityComparer<IListable>.Default.Equals(
                (IListable)c.Tag, item));

        if (index < 0)
            return;

        var control = this.AllItems[index];

        this.AllItems.RemoveAt(index);
        this.Controls.Remove(control);

        if (ReferenceEquals(this.SelectedControl, control))
            this.SelectedControl = null;

        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
    }

    internal void RemoveWhere(Func<IListable, bool> filter)
    {
        this.RemoveItems(this.AllItems.Select(c => (IListable)c.Tag).Where(filter));
    }

    public ListBoxNoScroll AddItems(IEnumerable<IListable> items)
    {
        foreach (var i in items)
            this.AddItem(i);
        return this;
    }
    public ListBoxNoScroll AddItems(params IListable[] items)
    {
        foreach (var i in items)
            this.AddItem(i);
        return this;
    }

    //public ListBoxNoScroll Clear()
    //{
    //    this.Controls.Clear();
    //    return this;
    //}
    public ListBoxNoScroll Clear()
    {
        this.Controls.Clear();
        this.AllItems.Clear();
        this.SelectedControl = null;

        return this;
    }
    public void RemoveItems(params IListable[] items)
    {
        foreach (var i in items)
            this.RemoveItem(i);
    }
    public void RemoveItems(IEnumerable<IListable> items)
    {
        foreach (var i in items)
            this.RemoveItem(i);
    }

    public void SelectItem(IListable obj)
    {
        this.SelectedControl = this.Controls.FirstOrDefault(i => i.Tag.Equals(obj));
    }

    public IListable SelectedItem { get { return this.SelectedControl == null ? default : (IListable)this.SelectedControl.Tag; } }

    #region IListSearchable implementations
    public void Filter(Func<IListable, bool> filter)
    {
        this.Controls.Clear();
        var validControls = this.AllItems.Where(c => filter((IListable)c.Tag)).ToArray();
        this.AddControlsBottomLeft(this.Spacing, validControls);
    }
    #endregion
}

[Obsolete($"Use {nameof(ListBoxFinal<>)}")]
public class ListBoxNoScroll<TObject> : GroupBox, IListSearchable<TObject>
{

    readonly Func<TObject, Control> ControlFactory;
    Control SelectedControl;

    public List<Control> AllItems = new();// => this.Controls;

    public Action<TObject> ItemChangedFunc = item => { };
    public IEnumerable<TObject> List = new List<TObject>();
    public int Spacing = 1;

    public ListBoxNoScroll(Func<TObject, Control> controlFactory, int spacing = 1)
    {
        this.ControlFactory = controlFactory;
        this.Spacing = spacing;
    }

    Control AddItem(TObject item)
    {
        var control = this.ControlFactory(item);
        control.Tag = item;
        //this.AddControlsBottomLeft(control);
        this.AddControlsBottomLeft(1, control);
        //if (this.Controls.Count > 1) // HACK
        //    control.Location.Y += Spacing;
        this.AllItems.Add(control);
        return control;
    }
    //void RemoveItem(TObject item)
    //{
    //    if (item is null)
    //        return;
    //    var listControls = this.Controls;
    //    var removedItemIndex = listControls.FindIndex(c => c.Tag.Equals(item));
    //    var prevY = listControls[removedItemIndex].Location.Y;
    //    for (int i = removedItemIndex + 1; i < listControls.Count; i++)
    //    {
    //        var r = listControls[i];
    //        r.Location.Y = prevY;
    //        prevY = r.Bottom + Spacing;
    //    }
    //    this.AllItems.Remove(listControls[removedItemIndex]);
    //    listControls.RemoveAt(removedItemIndex);
    //}
    void RemoveItem(TObject item)
    {
        if (item is null)
            return;

        var index = this.AllItems.FindIndex(
            c => EqualityComparer<TObject>.Default.Equals(
                (TObject)c.Tag, item));

        if (index < 0)
            return;

        var control = this.AllItems[index];

        this.AllItems.RemoveAt(index);
        this.Controls.Remove(control);

        if (ReferenceEquals(this.SelectedControl, control))
            this.SelectedControl = null;

        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
    }

    internal void RemoveWhere(Func<TObject, bool> filter)
    {
        this.RemoveItems(this.AllItems.Select(c => (TObject)c.Tag).Where(filter));
    }

    public ListBoxNoScroll<TObject> AddItems(IEnumerable<TObject> items)
    {
        foreach (var i in items)
            this.AddItem(i);
        //this.Validate();
        return this;
    }
    public ListBoxNoScroll<TObject> AddItems(params TObject[] items)
    {
        foreach (var i in items)
            this.AddItem(i);
        //this.Validate();
        return this;
    }
    //public ListBoxNoScroll<TObject> Clear()
    //{
    //    this.Controls.Clear();
    //    return this;
    //}
    public ListBoxNoScroll<TObject> Clear()
    {
        this.Controls.Clear();
        this.AllItems.Clear();
        this.SelectedControl = null;

        return this;
    }
    public int IndexOf(TObject item)
    {
        return this.AllItems.FindIndex(c => c.Tag.Equals(item));
    }
    public void Move(TObject item, int targetIndex)
    {
        var index = this.AllItems.FindIndex(c => c.Tag.Equals(item));
        targetIndex = System.Math.Clamp(targetIndex, 0, this.AllItems.Count - 1);
        if (index == targetIndex) return;
        var control = this.AllItems[index];
        this.AllItems.RemoveAt(index);
        this.AllItems.Insert(targetIndex, control);
        //this.Clear();
        this.Controls.Clear();
        this.AddControls(this.AllItems);
        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
    }
    public void RemoveItems(params TObject[] items)
    {
        foreach (var i in items)
            this.RemoveItem(i);
    }
    public void RemoveItems(IEnumerable<TObject> items)
    {
        foreach (var i in items)
            this.RemoveItem(i);
    }

    public void SelectItem(TObject obj)
    {
        this.SelectedControl = this.Controls.FirstOrDefault(i => i.Tag.Equals(obj));
    }

    public TObject SelectedItem { get { return this.SelectedControl == null ? default : (TObject)this.SelectedControl.Tag; } }

    #region IListSearchable implementations
    public void Filter(Func<TObject, bool> filter)
    {
        this.Controls.Clear();
        var validControls = this.AllItems.Where(c => filter((TObject)c.Tag)).ToArray();
        this.AddControlsBottomLeft(this.Spacing, validControls);
    }
    #endregion
}

[Obsolete($"Use {nameof(ListBoxFinal<>)}")]
public class ListBoxNoScroll<TObject, TControl> : GroupBox, IListSearchable<TObject>
  where TControl : Control//, new()
{

    readonly Func<TObject, TControl> ControlFactory;
    int maxWidth;
    TControl SelectedControl;
    public List<Control> AllItems = new();// this.Controls.Cast<TControl>().ToList();

    public Action<TObject> ItemChangedFunc = item => { };
    public IEnumerable<TObject> List = new List<TObject>();
    public int Spacing = 1;

    public ListBoxNoScroll(Func<TObject, TControl> controlFactory, int spacing = 1)
    {
        this.ControlFactory = controlFactory;
        this.Spacing = spacing;
        //this.AutoSize = false;
    }

    public TControl this[int index] => (TControl)this.AllItems[index];

    //void RemoveItem(TObject item)
    //{
    //    if (item is null)
    //        return;
    //    var listControls = this.Controls;
    //    var removedItemIndex = listControls.FindIndex(c => c.Tag.Equals(item));
    //    var prevY = listControls[removedItemIndex].Location.Y;
    //    for (int i = removedItemIndex + 1; i < listControls.Count; i++)
    //    {
    //        var r = listControls[i];
    //        r.Location.Y = prevY;
    //        prevY = r.Bottom + Spacing;
    //    }
    //    this.AllItems.Remove(listControls[removedItemIndex]);
    //    listControls.RemoveAt(removedItemIndex);
    //}
    void RemoveItem(TObject item)
    {
        if (item is null)
            return;

        var index = this.AllItems.FindIndex(
            c => EqualityComparer<TObject>.Default.Equals(
                (TObject)c.Tag, item));

        if (index < 0)
            return;

        var control = this.AllItems[index];

        this.AllItems.RemoveAt(index);
        this.Controls.Remove(control);

        if (ReferenceEquals(this.SelectedControl, control))
            this.SelectedControl = null;

        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
    }

    internal TControl GetControlAt(int index)
    {
        return (TControl)this.Controls[index];
    }

    internal TControl GetControlFor(TObject order)
    {
        return (TControl)this.AllItems.First(c => c.Tag.Equals(order));
    }
    internal void RemoveWhere(Func<TObject, bool> filter)
    {
        this.RemoveItems(this.AllItems.Select(c => (TObject)c.Tag).Where(filter));
    }

    public ListBoxNoScroll<TObject, TControl> AddItems(IEnumerable<TObject> items)
    {
        return this.AddItems([.. items]);
    }
    public ListBoxNoScroll<TObject, TControl> AddItems(params TObject[] items)
    {
        var currentY = this.Controls.Any() ? this.Controls.Last().BottomLeft.Y + this.Spacing : 0;
        var newControls = items.Select(i =>
        {
            var c = this.ControlFactory(i);
            c.Tag = i;
            c.Location.Y = currentY;
            //c.TooltipFunc = tt => { if (i is ITooltippable tooltippable) tooltippable.GetTooltipInfo(tt); };
            if (i is ITooltippable tooltippable)
                c.TooltipTargetFunc = () => tooltippable;
            currentY += c.Height + this.Spacing;
            this.AllItems.Add(c);
            //c.Layout(this.maxWidth, this.Height);
            return c;
        });
        var array = newControls.ToArray();
        this.AddControls(array);

        return this;
    }

    //public ListBoxNoScroll<TObject, TControl> Clear()
    //{
    //    this.Controls.Clear();
    //    return this;
    //}
    public ListBoxNoScroll<TObject, TControl> Clear()
    {
        this.Controls.Clear();
        this.AllItems.Clear();
        this.SelectedControl = null;

        return this;
    }
    public int IndexOf(TObject item)
    {
        return this.AllItems.FindIndex(c => c.Tag.Equals(item));
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="item"></param>
    /// <param name="targetIndex"></param>
    /// <returns>Returns the control of the relevant item, if the control was actually moved to another index.</returns>
    public TControl Move(TObject item, int targetIndex)
    {
        var index = this.AllItems.FindIndex(c => c.Tag.Equals(item));
        targetIndex = System.Math.Clamp(targetIndex, 0, this.AllItems.Count - 1);
        //if (index == targetIndex) return null;
        var control = this.AllItems[index];
        if (index == targetIndex) return null;// (TControl)control;

        this.AllItems.RemoveAt(index);
        this.AllItems.Insert(targetIndex, control);
        //this.Clear();
        //this.AddControls(this.AllItems);
        //this.Controls.AlignVertically(this.Spacing);
        this.Controls.Clear();
        this.AddControls(this.AllItems);
        //this.Controls.AlignVertically(this.Spacing);
        this.AlignVertically(this.Spacing);
        return (TControl)control;
    }
    //public override void OnLayout(int availableWidth, int availableHeight)
    //{
    //    this.maxWidth = availableWidth;
    //    //this.Height = availableHeight;
    //    foreach (var item in this.AllItems)
    //    {
    //        item.AutoSize = false;
    //        item.OnLayout(this.maxWidth, this.Height);
    //    }
    //}
    public void RemoveItems(params TObject[] items)
    {
        foreach (var i in items)
            this.RemoveItem(i);
    }
    public void RemoveItems(IEnumerable<TObject> items)
    {
        foreach (var i in items)
            this.RemoveItem(i);
    }

    public void SelectItem(TObject obj)
    {
        this.SelectedControl = this.Controls.FirstOrDefault(i => i.Tag.Equals(obj)) as TControl;
    }

    public int Count => this.AllItems.Count;
    public TObject SelectedItem { get { return this.SelectedControl == null ? default : (TObject)this.SelectedControl.Tag; } }

    #region IListSearchable implementations
    public void Filter(Func<TObject, bool> filter)
    {
        this.Controls.Clear();
        var validControls = this.AllItems.Where(c => filter((TObject)c.Tag)).ToArray();
        this.AddControlsBottomLeft(this.Spacing, validControls);
    }
    #endregion

}
