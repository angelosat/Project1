using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Blocks;
using Project1.Core.Graphics;
using Project1.Core.Input;
using Project1.Core.Input.CellRendering;
using Project1.Core.Networking;
using Project1.Core.Rendering;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Towns.Zones;
using Project1.Framework;
using Project1.Framework.Input;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Project1.Core.Towns.Tools;

class ToolZoningPositionsNew : ToolManagement
{
    readonly Icon _icon = new(UIManager.Icons32, 12, 32);
    protected IntVec3 Begin, End;
    protected Action<IntVec3, int, int, bool> Callback;
    bool Enabled;
    readonly BlockRenderer Renderer = new(Block.FaceHighlights[-IntVec3.UnitZ]);
    int Width, Height;

    public ToolZoningPositionsNew()
    {

    }

    public override Icon Icon => this._icon;
    public override bool TargetOnlyBlocks => true;

    public override Messages MouseLeftPressed(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.Enabled)
            return Messages.Default;
        if (this.Target == null)
            return Messages.Default;
        if (this.Target.Type != TargetType.Cell)
            return Messages.Default;
        if (this.Target.Face != Vector3.UnitZ)
            return Messages.Default;
        var pos = this.Target.Global;// +this.Target.Face; //DO I WANT the zone to contain the solid blocks under the empty space? or the empty space itself???

        this.Begin = pos;
        this.End = this.Begin;
        this.MeshDirty = true;
        this.Width = this.Height = 1;
        this.Enabled = true;
        this.Sync();
        return Messages.Default;
    }
    public override Messages MouseLeftUp(HandledMouseEventArgs e)
    {
        if (!this.Enabled)
            return Messages.Default;

        if (this.Target != null &&
            this.Target.Type == TargetType.Cell &&
            this.Target.Face == Vector3.UnitZ &&
            IsValidShape(this.Width, this.Height))
        {
            int x = Math.Min(this.Begin.X, this.End.X);
            int y = Math.Min(this.Begin.Y, this.End.Y);

            var begin = new IntVec3(x, y, this.Begin.Z);
            this.Callback(begin, this.Width, this.Height, IsRemoving());
        }

        this.Enabled = false;
        this.Sync();
        return Messages.Default;
    }
    //public override Messages MouseLeftUp(System.Windows.Forms.HandledMouseEventArgs e)
    //{
    //    if (!this.Enabled)
    //        return Messages.Default;
    //    if (this.Target == null)
    //        return Messages.Default;
    //    if (this.Target.Type != TargetType.Cell)
    //        return Messages.Default;
    //    if (this.Target.Face != Vector3.UnitZ)
    //        return Messages.Default;
    //    if (!IsValidShape(this.Width, this.Height))
    //        return Messages.Default;
    //    int x = Math.Min(this.Begin.X, this.End.X);
    //    int y = Math.Min(this.Begin.Y, this.End.Y);

    //    var begin = new IntVec3(x, y, this.Begin.Z);
    //    this.Callback(begin, this.Width, this.Height, IsRemoving());

    //    this.Removing = false;
    //    this.Enabled = false;
    //    this.ResetMouseLeftState();
    //    this.Sync();
    //    return Messages.Default;
    //}
    public override Messages MouseRightDown(System.Windows.Forms.HandledMouseEventArgs e)
    {
        if (this.Enabled)
        {
            this.Enabled = false;
            this.Sync();
            return Messages.Default;
        }
        else
            return Messages.Remove;
    }
    public override void Update()
    {
        base.Update();
        if (!this.Enabled)
            return;
        if (this.Target == null)
            return;
        if (this.Target.Type != TargetType.Cell)
            return;
        var newEnd = new IntVec3(this.Target.Global.XY(), this.Begin.Z);
        if (this.End != newEnd)
        {
            this.End = newEnd;
            this.MeshDirty = true;
        }
        var w = (int)Math.Abs(this.Target.Global.X - this.Begin.X) + 1;
        var h = (int)Math.Abs(this.Target.Global.Y - this.Begin.Y) + 1;
        this.Width = w;
        this.Height = h;
    }
    public override void UpdateRemote(InteractionTarget target)
    {
        if (target.Type == TargetType.Cell)
            this.End = new(target.Global.XY(), this.Begin.Z);
    }

    protected override void ReadData(IDataReader r)
    {
        this.Enabled = r.ReadBoolean();
        this.Begin = r.ReadIntVec3();
    }
    protected override void WriteData(IDataWriter w)
    {
        w.Write(this.Enabled);
        w.Write(this.Begin);
    }

    internal override void DrawAfterWorldRemote(MySpriteBatch sb, RenderContext ctx, PlayerData player)
    {
        this.DrawGrid(sb, ctx, Color.Red);
    }
    internal override void DrawBeforeWorld(MySpriteBatch sb, RenderContext ctx)
    {
        if (!this.Enabled)
            return;
        var map = ctx.Map;
        if (this.MeshDirty)
        {
            this.MeshDirty = false;
            this.Renderer.CreateMesh(ctx, GetPositions(map, this.Begin, this.End));
        }
        this.Renderer.DrawBlocks(ctx);
    }
    internal override void DrawUI(SpriteBatch sb, MapView viewport)
    {
        base.DrawUI(sb, viewport);

        this.Icon.Draw(sb, UIManager.Mouse);
        if (IsRemoving())
        {
            var icondelete = Icon.Cross;
            icondelete.Draw(sb, UIManager.Mouse + new Vector2(this.Icon.SourceRect.Width / 2, 0));
        }
        if (!this.Enabled)
            return;
        UIManager.DrawStringOutlined(sb, $"{this.Width} x {this.Height}", UIManager.Mouse, Vector2.UnitY);
    }

    private void DrawGrid(MySpriteBatch sb, RenderContext ctx, Color color)
    {
        if (!this.Enabled)
            return;
        var validpositions = GetPositions(ctx.Map, this.Begin, this.End);
        ctx.Renderer.DrawGridCells(sb, color * .5f, validpositions);
    }
    private static IEnumerable<IntVec3> GetPositions(MapBase map, IntVec3 a, IntVec3 b)
    {
        var validpositions = a.GetBox(b).Where(v => Zone.IsPositionValid(map, v)).Select(v => v.Above);
        return validpositions;
    }
    private static bool IsRemoving()
        => InputState.IsKeyDown(System.Windows.Forms.Keys.ControlKey);
    private static bool IsValidShape(int w, int h)
    {
        if (w < 1)
            return false;
        if (h < 1)
            return false;
        return true;
    }
}
