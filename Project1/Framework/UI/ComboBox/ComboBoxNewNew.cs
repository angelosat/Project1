using Microsoft.Xna.Framework;
using Project1.Framework.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Framework.UI;

class ComboBoxSelectionChangedEventArgs<T> : EventArgs
{
    public T PreviousItem { get; }
    public T SelectedItem { get; }
    public bool HadPreviousItem { get; }
    public ComboBoxSelectionChangedEventArgs(
    T previousItem,
    T selectedItem,
    bool hadPreviousItem)
    {
        this.PreviousItem = previousItem;
        this.SelectedItem = selectedItem;
        this.HadPreviousItem = hadPreviousItem;
    }
}

class ComboBoxFinalFinal<T> : GroupBox
{
    readonly ButtonFinal Button;
    readonly ListBoxFinal<T> ListControl;

    readonly Func<T, string> ItemTextGetter;
    readonly Func<IEnumerable<T>> ItemsGetter;

    //T _selectedItem;

    public T SelectedItem => this.ListControl.SelectedItem;
    public bool HasSelectedItem => this.ListControl.HasSelectedItem;

    public event EventHandler<ComboBoxSelectionChangedEventArgs<T>> SelectionChanged;

    public ComboBoxFinalFinal(
        IEnumerable<T> items,
        T selectedItem,
        int width,
        Func<T, string> itemTextGetter)
    {
        this.ItemTextGetter = itemTextGetter;

        this.ListControl = new ListBoxFinal<T>(
    item => this.CreateItemButton(item, width));
        this.ListControl.AddItems(items);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
        .HideOnAnyClick();
        this.Button = new ButtonFinal(
            () => this.HasSelectedItem
    ? this.ItemTextGetter(this.SelectedItem)
    : "undefined",
            this.BtnPress,
            width);

        this.Controls.Add(this.Button);

        this.SetSelectedItem(selectedItem);
    }

    public ComboBoxFinalFinal(
        Func<IEnumerable<T>> itemsGetter,
        T selectedItem,
        int width,
        Func<T, string> itemTextGetter)
    {
        this.ItemsGetter = itemsGetter;
        this.ItemTextGetter = itemTextGetter;

        this.ListControl = new ListBoxFinal<T>(
    item => this.CreateItemButton(item, width));
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
        .HideOnAnyClick();
        this.Initialize(this.ItemsGetter());

        this.Button = new ButtonFinal(
            () => this.HasSelectedItem
    ? this.ItemTextGetter(this.SelectedItem)
    : "undefined",
            this.BtnPress,
            width);

        this.Controls.Add(this.Button);

        this.SetSelectedItem(selectedItem);
    }

    private void BtnPress()
    {
        if (!this.Active)
            return;

        if (this.ItemsGetter is not null)
            this.Initialize(this.ItemsGetter());

        var panel = this.ListControl.TopLevelControl;// as PanelScrollable;

        panel.Layer = this.TopLevelControl.Layer;
        panel.Refresh();
        panel.SnapToMouse();
        panel.Show();
        panel.BringToFront();
    }
    public ComboBoxFinalFinal<T> Initialize(IEnumerable<T> items)
    {
        var selectedItem = this.SelectedItem;
        var hadSelection = this.HasSelectedItem;

        this.ListControl.Clear();
        this.ListControl.AddItems(items);

        if (hadSelection)
            this.ListControl.SelectItem(selectedItem);
        this.Button.Invalidate();
        return this;
    }
    public void SetSelectedItem(T item)
    {
        this.ListControl.SelectItem(item);
        this.Button.Invalidate();
    }

    private void SelectItem(T item)
    {
        if (this.ListControl.IndexOf(item) < 0)
            return;

        var previousItem = this.SelectedItem;
        var hadPreviousItem = this.HasSelectedItem;

        if (hadPreviousItem &&
            EqualityComparer<T>.Default.Equals(previousItem, item))
        {
            return;
        }

        this.ListControl.SelectItem(item);
        this.Button.Invalidate();

        this.SelectionChanged?.Invoke(
    this,
    new ComboBoxSelectionChangedEventArgs<T>(
        previousItem,
        item,
        hadPreviousItem));
    }

    private ButtonFinal CreateItemButton(T item, int width)
    {
        return new ButtonFinal(
            () => this.ItemTextGetter(item),
            () =>
            {
                this.SelectItem(item);
                this.ListControl.TopLevelControl.Hide();
            },
            width);
    }
}

[Obsolete($"Use {nameof(ComboBoxFinalFinal<>)}")]
class ComboBoxFinal<T> : GroupBox
{
    readonly ButtonFinal Button;
    readonly ListBoxNoScroll<T, ButtonFinal> ListControl;
    readonly Func<T> CurrentlySelectedGetter;
    readonly Func<IEnumerable<T>> ItemsGetter;
    public ComboBoxFinal(Func<IEnumerable<T>> itemsGetter, int width, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.ItemsGetter = itemsGetter;
        this.Button = new ButtonFinal(() => this.CurrentlySelectedGetter != null ? nameGetter(this.CurrentlySelectedGetter()) : "undefined", this.BtnPress, width);

        //var itemwidth = width - (int)this.Button.Font.MeasureString(label).X;
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, width));
        this.ListControl//.ToPanelScrollable(ScrollModes.Vertical)//.ToPanel()
            .HideOnAnyClick();
        //this.ListControl.BackgroundColor = Color.Black * .5f;

        this.Controls.Add(this.Button);
    }
    public ComboBoxFinal(IEnumerable<T> list, int width, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.Button = new ButtonFinal(() => this.CurrentlySelectedGetter != null ? nameGetter(this.CurrentlySelectedGetter()) : "undefined", this.BtnPress, width);
        var maxVisibleItems = list.Count();
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, width))
            .AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)//.ToPanel()
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }
    public ComboBoxFinal(IEnumerable<T> list, int width, Func<T, string> labelGetter, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.Button = new ButtonFinal(() => this.CurrentlySelectedGetter != null ? labelGetter(this.CurrentlySelectedGetter()) : "undefined", this.BtnPress, width);
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, width))
            .AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)//.ToPanel()
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }
    public ComboBoxFinal(int width, string label, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter, Func<IEnumerable<T>> itemsGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.ItemsGetter = itemsGetter;
        this.Button = new ButtonFinal(() =>
            //$"{label}: {(this.CurrentlySelectedGetter() is T item ? nameGetter(item) : "none")}", BtnPress, width);
            $"{label}: {nameGetter(this.CurrentlySelectedGetter())}", this.BtnPress, width);

        var itemwidth = width - (int)this.Button.Font.MeasureString(label).X;
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, itemwidth));
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)//.ToPanel()
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }

    public ComboBoxFinal(IEnumerable<T> list, int width, string label, Func<T, string> nameGetter, Func<string> currentlySelectedGetter, Action<T> callBack)
    {
        this.Button = new ButtonFinal(() =>
            $"{label}: {currentlySelectedGetter?.Invoke() ?? "undefined"}", this.BtnPress, width);

        var itemwidth = width - (int)this.Button.Font.MeasureString(label).X;
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, itemwidth))
            .AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }
    public ComboBoxFinal(IEnumerable<T> list, int width, string label, Func<T, string> nameGetter, Func<T> currentlySelectedGetter, Action<T> callBack)
    {
        this.Button = new ButtonFinal(() =>
            $"{label}: {(currentlySelectedGetter() is T item ? nameGetter(item) : "none")}", this.BtnPress, width);

        var itemwidth = width - (int)this.Button.Font.MeasureString(label).X;
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, itemwidth)).AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick();
        this.Controls.Add(this.Button);
    }
    ButtonFinal CreateButton(T i, Func<T, string> labelGetter, Action<T> callBack, int width)
    {
        return new ButtonFinal(() => labelGetter(i), () => onSelect(i), width);

        return new ButtonFinal(labelGetter(i), () => onSelect(i), width);
        void onSelect(T i)
        {
            callBack(i);
            this.ListControl.TopLevelControl.Hide();
        }
    }
    private void BtnPress()
    {
        if (this.ItemsGetter is not null)
        {
            var itemsGot = this.ItemsGetter();
            if (!itemsGot.Any())
                return;
            this.Initialize(itemsGot);
        }
        var panel = this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick(); //this.ListControl.TopLevelControl as PanelScrollable;
        panel.Layer = this.TopLevelControl.Layer;


        //if(panel.Height > UIManager.Height)
        //{
        //    // shorten list and enable scrollbars
        //    panel.Height = UIManager.Height;    
        //}
        panel.Refresh();
        panel.SnapToMouse();
        panel.Show();
        panel.BringToFront();

    }
    public ComboBoxFinal<T> Initialize(IEnumerable<T> items)
    {
        this.ListControl.Clear();
        this.ListControl.AddItems(items);
        return this;
    }
}

[Obsolete($"Use {nameof(ComboBoxFinalFinal<>)}")]
class ComboBoxNewNew<T> : GroupBox
{
    readonly ButtonFinal Button;
    readonly ListBoxNoScroll<T, ButtonFinal> ListControl;
    readonly Func<T> CurrentlySelectedGetter;
    readonly Func<IEnumerable<T>> ItemsGetter;
    public ComboBoxNewNew(int width, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter, Func<IEnumerable<T>> itemsGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.ItemsGetter = itemsGetter;
        this.Button = new ButtonFinal(() => this.CurrentlySelectedGetter != null ? nameGetter(this.CurrentlySelectedGetter()) : "undefined", this.BtnPress, width);

        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, width));
        this.ListControl//.ToPanelScrollable(width: width, height: width, ScrollModes.Vertical, BackgroundStyle.PanelNew)
            .HideOnAnyClick();
        this.ListControl.BackgroundColor = Color.Black * .5f;
        this.Controls.Add(this.Button);
    }
    public ComboBoxNewNew(IEnumerable<T> list, int width, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.Button = new ButtonFinal(() => this.CurrentlySelectedGetter != null ? nameGetter(this.CurrentlySelectedGetter()) : "undefined", this.BtnPress, width);
        var maxVisibleItems = list.Count();
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, width))
            .AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }
    public ComboBoxNewNew(IEnumerable<T> list, int width, Func<T, string> labelGetter, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.Button = new ButtonFinal(() => this.CurrentlySelectedGetter != null ? labelGetter(this.CurrentlySelectedGetter()) : "undefined", this.BtnPress, width);
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, width))
            .AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }

    public ComboBoxNewNew(int width, string label, Func<T, string> nameGetter, Action<T> callBack, Func<T> currentlySelectedGetter, Func<IEnumerable<T>> itemsGetter)
    {
        this.CurrentlySelectedGetter = currentlySelectedGetter;
        this.ItemsGetter = itemsGetter;
        this.Button = new ButtonFinal(() =>
            //$"{label}: {(this.CurrentlySelectedGetter() is T item ? nameGetter(item) : "none")}", BtnPress, width);
            $"{label}: {nameGetter(this.CurrentlySelectedGetter())}", this.BtnPress, width);

        var itemwidth = width - (int)this.Button.Font.MeasureString(label).X;
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, itemwidth));
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }

    public ComboBoxNewNew(IEnumerable<T> list, int width, string label, Func<T, string> nameGetter, Func<string> currentlySelectedGetter, Action<T> callBack)
    {
        this.Button = new ButtonFinal(() =>
            $"{label}: {currentlySelectedGetter?.Invoke() ?? "undefined"}", this.BtnPress, width);

        var itemwidth = width - (int)this.Button.Font.MeasureString(label).X;
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, itemwidth))
            .AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick();

        this.Controls.Add(this.Button);
    }
    public ComboBoxNewNew(IEnumerable<T> list, int width, string label, Func<T, string> nameGetter, Func<T> currentlySelectedGetter, Action<T> callBack)
    {
        this.Button = new ButtonFinal(() =>
            $"{label}: {(currentlySelectedGetter() is T item ? nameGetter(item) : "none")}", this.BtnPress, width);

        var itemwidth = width - (int)this.Button.Font.MeasureString(label).X;
        this.ListControl = new ListBoxNoScroll<T, ButtonFinal>(i => this.CreateButton(i, nameGetter, callBack, itemwidth)).AddItems(list);
        this.ListControl.ToPanelScrollable(ScrollModes.Vertical)
            .HideOnAnyClick();
        this.Controls.Add(this.Button);
    }
    ButtonFinal CreateButton(T i, Func<T, string> labelGetter, Action<T> callBack, int width)
    {
        return new ButtonFinal(labelGetter(i), () => onSelect(i), width);
        void onSelect(T i)
        {
            callBack(i);
            this.ListControl.TopLevelControl.Hide();
        }
    }
    private void BtnPress()
    {
        if (this.ItemsGetter is not null)
            this.Initialize(this.ItemsGetter());
        var panel = this.ListControl.TopLevelControl as PanelScrollable;
        panel.Layer = this.TopLevelControl.Layer;
        //if(panel.Height > UIManager.Height)
        //{
        //    // shorten list and enable scrollbars
        //    panel.Height = UIManager.Height;    
        //}
        panel.Refresh();
        panel.SnapToMouse();
        panel.Show();
        panel.BringToFront();

    }
    //public override void OnUIScaleChanged(float oldScale, float newScale)
    //{
    //    base.OnUIScaleChanged(oldScale, newScale);
    //    this.OnResolutionChanged();
    //}
    //internal override void OnResolutionChanged()
    //{
    //    base.OnResolutionChanged();
    //    var panel = this.ListControl.TopLevelControl as PanelScrollable;
    //    //panel.Height = Math.Min(UIManager.Height, this.ListControl.Height + 2 * panel.Padding);
    //    panel.Refresh();
    //}
    public ComboBoxNewNew<T> Initialize(IEnumerable<T> items)
    {
        this.ListControl.Clear();
        this.ListControl.AddItems(items);
        return this;
    }
}
