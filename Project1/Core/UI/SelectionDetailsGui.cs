using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.UI;

public sealed class SelectionDetailsGui : SelectionBoundControl
{
    IEnumerable<Control> Contents;
    //PanelWithVerticalTabs<Label> PanelMain;
    //PanelWithVerticalTabs<Label> PanelMain;
    readonly PanelWithHorizontalTabs PanelMain;
    public SelectionDetailsGui()
    {
        this.PanelMain = new(400, 400);
        this.AddControls(this.PanelMain);
    }

    protected internal override void OnBind(ISelectable selectable)
    {
        this.Contents = selectable.GetInspectorTabs().Select(c =>
        {
            var ctrl = Activator.CreateInstance(c.type) as SelectionBoundControl;
            ctrl.Name = c.label;
            return ctrl;
        }).ToList();
        this.PanelMain.InitTabs([.. this.Contents]);
        foreach (var c in this.Contents)
            ((SelectionBoundControl)c).Bind(selectable);
        this.Validate();
    }
}
