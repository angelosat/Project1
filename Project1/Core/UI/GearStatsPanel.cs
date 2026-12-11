using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Gear;
using Project1.Framework.UI;
using System;

namespace Project1.Core.UI;

[Obsolete]
class GearStatsPanel : SelectionBoundControl
{
    GearComp Gear;

    protected internal override void OnBind(ISelectable selectable)
    {
        if (selectable is not Actor actor)
            return;
        Build(actor);
    }

    private void Build(Actor actor)
    {
        this.Controls.Clear();
        this.Gear = actor.GetComponent<GearComp>();

        //var statsCache = actor.Stats.GetAllStatRuntimes();
        //foreach (var stat in statsCache)
        //    AddControls(new LabelNew(() => $"{stat.Def.LabelReadable}: {stat.Format()} + {stat.Mod}").InvalidateOn(stat.Notifier));
        var statsCache = actor.Stats.GetAllStatRuntimesNew();
        foreach (var stat in statsCache)
            AddControls(new LabelNew(() => 
            $"{stat.Key.StatDef.LabelReadable}:{stat.Key.TargetDef?.LabelReadable ?? string.Empty} {stat.Format()} + {stat.Mod}").InvalidateOn(stat.Notifier));
        AlignTopToBottom();
    }
}