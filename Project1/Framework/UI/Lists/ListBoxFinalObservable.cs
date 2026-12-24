using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Framework.Helpers;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Linq;

namespace Project1.Framework.UI;

public class ListBoxFinalObservable<TObject> : ListBoxFinal<TObject>
where TObject : IListable
{
    public ObservableCollection<TObject> Source = null!;

    public ListBoxFinalObservable(ObservableCollection<TObject> objects)
        : base(item => item.GetListControlGui(), 1)
    {
        this.Bind(objects);
    }

    public ListBoxFinalObservable<TObject> Bind(ObservableCollection<TObject> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        if (collection == this.Source)
            return this;

        this.Source?.CollectionChanged -= this.List_CollectionChanged;

        this.Source = collection;
        this.Source.CollectionChanged += this.List_CollectionChanged;

        this.ResetItems(collection);
        Debug.WriteLine($"Bind: Source={this.Source.Count}, Items={this.Count}");
        return this;
    }
    public Control CreateFilters(
        params (string name, Func<TObject, bool> filter)[] filters)
    {
        Func<TObject, bool> selectedFilter = null;

        return new GroupBox().AddControlsLineWrap(
            filters.Select(f => new ButtonFinal(
                f.name,
                () => SelectFilter(f.filter))
            {
                IsToggledFunc = () => selectedFilter == f.filter
            }));

        void SelectFilter(Func<TObject, bool> filter)
        {
            selectedFilter = filter;
            this.Filter(filter);
        }
    }

    void List_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                this.InsertItems(
                    e.NewStartingIndex,
                    e.NewItems.Cast<TObject>());
                break;

            case NotifyCollectionChangedAction.Remove:
                this.RemoveItemsAt(
                    e.OldStartingIndex,
                    e.OldItems.Count);
                break;

            case NotifyCollectionChangedAction.Replace:
                this.ReplaceItemsAt(
                    e.OldStartingIndex,
                    e.OldItems.Count,
                    e.NewItems.Cast<TObject>());
                break;

            case NotifyCollectionChangedAction.Move:
                this.MoveAt(
                    e.OldStartingIndex,
                    e.NewStartingIndex);
                break;

            case NotifyCollectionChangedAction.Reset:
                this.ResetItems(this.Source);
                break;

            default:
                this.ResetItems(this.Source);
                break;
        }
        Debug.WriteLine($"CollectionChanged ({e.Action}): Source={this.Source.Count}, Items={this.Count}");
    }
    public override void Draw(SpriteBatch sb, Rectangle viewport)
    {
        base.Draw(sb, viewport);
        //this.BoundsScreen.DrawHighlight(sb, Color.Lime * .5f);
    }
}
