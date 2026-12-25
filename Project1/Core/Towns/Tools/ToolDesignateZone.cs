using Project1.Core.Screens;
using Project1.Core.Towns.Zones;
using Project1.Framework;

namespace Project1.Core.Towns.Tools;

class ToolDesignateZone : ToolZoningPositionsNew
{
    readonly string _helpText = $"Control: Delete zones";// "Hold control to clear designations";
    int ClickedZoneID;
    readonly int CurrentZoneID;
    readonly ZoneDef Def;
    readonly Town Town;

    public ToolDesignateZone()
    {

    }
    public ToolDesignateZone(Town town, ZoneDef def)
    {
        this.Def = def;
        this.CurrentZoneID = 0;
        this.Callback = this.Perform;
        this.Town = town;
    }

    int EditingZone => this.CurrentZoneID != 0 ? this.CurrentZoneID : this.ClickedZoneID;
    public override string HelpText => _helpText;

    public override Messages MouseLeftPressed(System.Windows.Forms.HandledMouseEventArgs e)
    {
        base.MouseLeftPressed(e);
        var zone = this.Town.GetZoneAt(this.Begin);
        this.ClickedZoneID = zone != null ? zone.ID : 0;
        return Messages.Default;
    }

    void Perform(IntVec3 begin, int width, int height, bool isRemoval)
    {
        var end = new IntVec3(begin.X + width - 1, begin.Y + height - 1, begin.Z);
        Ingame.Instance.Events.Post(new PlayerAddingZoneEvent(this.Def, this.EditingZone, Ingame.Net.MainView.Map.ID, begin, end, isRemoval));
    }
}
