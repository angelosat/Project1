using Project1.Framework.Events;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.UI;

public class PanelWithTabs : GroupBox
{
    public PanelWithTabs(int w, int h, IEnumerable<Control> namedControls)
    {
        Panel panel = null;
        ScrollableBoxNewNewNew panelClient = null;
        var groupboxTabs = UIHelper.Wrap(namedControls.Select(tab => new ButtonFinal(tab.Name, () => selectTab(tab))), w);
        panelClient = new ScrollableBoxNewNewNew(w + ScrollbarV.DefaultWidth, h - groupboxTabs.Height, ScrollModes.Vertical);
        panel = new() { AutoSize = true };
        panel.AddControls(panelClient);
        Control selectedTab = null;

        var tabs = UIHelper.Wrap(namedControls.Select(tab => new ButtonFinal(tab.Name, () => selectTab(tab))), w);

        selectTab(namedControls.First());

        this.AddControlsVertically(//0, Alignment.Horizontal.Right,
            tabs,
            panel);
       
        void selectTab(Control tab)
        {
            selectedTab = tab;
            panelClient.ClearControls();
            panelClient.AddControls(tab);
        }
    }
}
public class PanelWithHorizontalTabs : GroupBox
{
    public static readonly int DefaultSize = 256, DefaultTabsListSize = 64;// 96; //128
    Control SelectedTab;
    readonly ScrollableBoxNewNewNew PanelClient;
    //readonly ListBoxNoScroll<Control> TabsList;
    readonly GroupBox Tabs;
    ChangeNotifier Notifier = new();
    public PanelWithHorizontalTabs() : this(DefaultSize, DefaultSize)
    {

    }
    public PanelWithHorizontalTabs(int w, int h)
    {
        //this.TabsList = new(c => new Button(c.Name, () => SelectTab(c), DefaultTabsListSize) { IsToggledFunc = () => this.SelectedTab == c });
        this.Tabs = new();
        Panel panel = null, panelTabs;
        ScrollableBoxNewNewNew
            panelClientTabs = null;
        panelClientTabs = new ScrollableBoxNewNewNew(DefaultTabsListSize + ScrollbarV.DefaultWidth, h, ScrollModes.Vertical);
        //panelClientTabs.AddControls(this.TabsList);
        this.PanelClient = new ScrollableBoxNewNewNew(w + ScrollbarV.DefaultWidth, h, ScrollModes.Vertical) { Autoscroll = true };
        panel = new() { AutoSize = true };
        panelTabs = new() { AutoSize = true };
        panel.AddControls(this.PanelClient);
        panelTabs.AddControls(panelClientTabs);

        this.AddControlsHorizontally(//0, Alignment.Horizontal.Right,
            panelTabs,
            panel);
    }

    public PanelWithHorizontalTabs InitTabs(params Control[] namedControls)
    {
        this.Tabs.Controls.Clear();
        this.Tabs.AddControlsLineWrap(namedControls.Select(c =>
            new ButtonFinal(c.Name, () => {
                SelectTab(c);
                this.Notifier.Notify();
            })//));//, DefaultTabsListSize) 
            {
                IsToggledFunc = () => this.SelectedTab == c
            }
            .InvalidateOn(this.Notifier) as ButtonBaseNew));
        this.Controls.Clear();
        this.AddControlsVertically(
            this.Tabs, 
            this.PanelClient);
        if (!namedControls.Contains(this.SelectedTab))
            SelectTab(namedControls.FirstOrDefault());
        return this;
    }
    void SelectTab(Control tab)
    {
        SelectedTab = tab;
        this.PanelClient.ClearControls();
        if (tab != null)
            this.PanelClient.AddControls(tab);
    }

}
public class PanelWithVerticalTabs : GroupBox
{
    public static readonly int DefaultSize = 256, DefaultTabsListSize = 64;// 96; //128
    Control SelectedTab;
    readonly ScrollableBoxNewNewNew PanelClient;
    readonly ListBoxNoScroll<Control> TabsList;
    public PanelWithVerticalTabs() : this(DefaultSize, DefaultSize)
    {
        
    }
    public PanelWithVerticalTabs(int w, int h)
    {
        this.TabsList = new(c => new ButtonFinal(c.Name, () => SelectTab(c), DefaultTabsListSize) { IsToggledFunc = () => this.SelectedTab == c });
        Panel panel = null, panelTabs;
        ScrollableBoxNewNewNew 
            panelClientTabs = null;
        panelClientTabs = new ScrollableBoxNewNewNew(DefaultTabsListSize + ScrollbarV.DefaultWidth, h, ScrollModes.Vertical);
        panelClientTabs.AddControls(this.TabsList);
        this.PanelClient = new ScrollableBoxNewNewNew(w + ScrollbarV.DefaultWidth, h, ScrollModes.Vertical);
        panel = new() { AutoSize = true };
        panelTabs = new() { AutoSize = true };
        panel.AddControls(this.PanelClient);
        panelTabs.AddControls(panelClientTabs);

        this.AddControlsHorizontally(//0, Alignment.Horizontal.Right,
            panelTabs,
            panel);
    }
    public PanelWithVerticalTabs InitTabs(params Control[] namedControls)
    {
        this.TabsList.Clear();
        this.TabsList.AddItems(namedControls);
        if (!namedControls.Contains(this.SelectedTab))
            SelectTab(namedControls.FirstOrDefault());
        return this;
    }
    void SelectTab(Control tab)
    {
        SelectedTab = tab;
        this.PanelClient.ClearControls();
        if(tab != null) 
            this.PanelClient.AddControls(tab);
    }
    
}

public class PanelWithVerticalTabs<T> : GroupBox where T : ButtonBase, new()
{
    public static readonly int DefaultSize = 256, DefaultTabsListSize = 64;// 96; //128
    Control SelectedTab;
    readonly ScrollableBoxNewNewNew PanelClient;
    readonly ListBoxNoScroll<Control> TabsList;
    public PanelWithVerticalTabs() : this(DefaultSize, DefaultSize)
    {

    }
    public PanelWithVerticalTabs(int w, int h)
    {
        //this.TabsList = new(c => new Button(c.Name, () => SelectTab(c), 128) { IsToggledFunc = () => this.SelectedTab == c });
        this.TabsList = new(c => new T() { Text = c.Name, Active = true, LeftClickAction = () => SelectTab(c), 
            Width = DefaultTabsListSize,//128, 
            IsToggledFunc = () => this.SelectedTab == c });
        Panel panel = null, panelTabs;
        //ScrollableBoxNewNewNew
        //    panelClientTabs = null;
        //panelClientTabs = new ScrollableBoxNewNewNew(128 + ScrollbarV.DefaultWidth, h, ScrollModes.Vertical);
        var panelClientTabs = ScrollableBoxNewNewNew.FromWidth(this.TabsList, DefaultTabsListSize, h);
        //panelClientTabs.AddControls(this.TabsList);
        this.PanelClient = new ScrollableBoxNewNewNew(w + ScrollbarV.DefaultWidth, h, ScrollModes.Vertical) { Autoscroll = true };
        panel = new() { AutoSize = true };
        panelTabs = new() { AutoSize = true };
        panel.AddControls(this.PanelClient);
        panelTabs.AddControls(panelClientTabs);

        this.AddControlsHorizontally(//0, Alignment.Horizontal.Right,
            panelTabs,
            panel);
    }
    public PanelWithVerticalTabs<T> InitTabs(params Control[] namedControls)
    {
        this.TabsList.Clear();
        this.TabsList.AddItems(namedControls);
        if (!namedControls.Contains(this.SelectedTab))
            SelectTab(namedControls.FirstOrDefault());
    
        return this;
    }
    void SelectTab(Control tab)
    {
        SelectedTab = tab;
        this.PanelClient.ClearControls();
        if (tab != null)
            this.PanelClient.AddControls(tab);
    }

}