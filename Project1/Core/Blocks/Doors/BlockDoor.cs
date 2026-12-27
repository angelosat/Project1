using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Construction;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Legacy.Crafting;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Graphics;
using Project1.Framework.UI;
using SharpDX.Direct3D9;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Blocks.Doors;

public sealed class BlockDoor : Block
{
    const byte MaskOpen = 0b1, MaskLocked = 0b10;
    static readonly AtlasDepthNormals.Node.Token[] Orientations = new AtlasDepthNormals.Node.Token[4];

    public BlockDoor()
        : base("Door", 0, 1, true, true)
    {
        this.HidingAdjacent = false;
        this.Ingredient = new Ingredient(amount: 4).IsBuildingMaterial();

        var ndepth = Game1.Instance.Content.Load<Texture2D>("graphics/items/blocks/doors/doorndepth");
        var wdepth = Game1.Instance.Content.Load<Texture2D>("graphics/items/blocks/doors/doorwdepth");
        var nnormals = Game1.Instance.Content.Load<Texture2D>("graphics/items/blocks/doors/doornnormals");
        var wnormals = Game1.Instance.Content.Load<Texture2D>("graphics/items/blocks/doors/doorwnormals");

        Orientations[0] = Atlas.Load("blocks/doors/doors", BlockDepthMap, NormalMap);
        Orientations[1] = Atlas.Load("blocks/doors/doore", BlockDepthMap, NormalMap);
        Orientations[2] = Atlas.Load("blocks/doors/doorn", ndepth, nnormals);
        Orientations[3] = Atlas.Load("blocks/doors/doorw", wdepth, wnormals);
        this.BuildProperties.Category = ConstructionCategoryDefOf.Doors;
        this.BuildProperties.Dimension = 8;
        this.Size = new(1, 1, 2);
    }

    public override bool IsRoomBorder => true;
    public override bool Multi => true;
    public override BoundingBox GetBoundingBox(MapBase map, IntVec3 global) => 
        new(new(global.X - .5f, global.Y - .5f, global.Z), new(global.X + .5f, global.Y + .5f, global.Z + 2));

    public static byte GetData(bool open, bool locked)
    {
        byte val = 0;
        if (open)
            val |= MaskOpen;
        if (locked)
            val |= MaskLocked;
        return val;
    }
    public static (bool open, bool locked) GetState(byte data)
    {
        return ((data & MaskOpen) == MaskOpen, (data & MaskLocked) == MaskLocked);
    }
    public static (bool open, bool locked) GetState(MapBase map, IntVec3 cell)
    {
        var data = map.GetBlockData(cell);
        return ((data & MaskOpen) == MaskOpen, (data & MaskLocked) == MaskLocked);
    }
    public static void Read(byte data, out bool locked, out bool open/*, out int part*/)
    {
        locked = IsLocked(data);
        open = IsOpen(data);
        //part = GetPart(data);
    }
    public static bool IsLocked(byte data)
    {
        return GetState(data).locked;
    }
    public static bool IsOpen(byte data)
    {
        return GetState(data).open;
    }
    /// <summary>
    /// returns z-distance from bottom block
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    /// 
    //public static int GetPart(byte data)
    //{
    //    return data & 0x3;
    //}

    public override bool IsOpaque(byte blockData)
    {
        return !IsOpen(blockData);
    }

    internal override bool IsPathable(byte blockData, Vector3 blockCoords)
    {
        return !IsLocked(blockData);
    }
    //internal override void OnPlaced(MapBase map, IntVec3 global, MaterialDef material, byte data, int variation, int orientation, bool notify = true)
    //{
    //    var positions = new IntVec3[2];
    //    for (int i = 0; i < 2; i++)
    //    {
    //        var g = global + new IntVec3(0, 0, i);
    //        positions[i] = g;
    //        byte _data = 0;// (byte)i;
    //        map.SetBlock(g, this.BlockDef, material, _data, variation, orientation, false);
    //    }
    //    if (notify)
    //        map.NotifyBlocksChanged(positions);

    //    // DETECT HOUSE
    //    // find which side is enterior by checking heightmap
    //    var back = global - IntVec3.UnitY;
    //    var front = global + IntVec3.UnitY;
    //    var backHeightMap = map.GetHeightmapValue(back);
    //    var frontHeightMap = map.GetHeightmapValue(front);
    //    var backIsInside = back.Z < backHeightMap;
    //    var frontIsInside = front.Z < frontHeightMap;
    //    if (backIsInside)
    //    {
    //        //flood fill to find all enterior
    //    }
    //}

    private static IntVec3 GetCenter(byte data)
    {
        byte masked = data &= 0x1;
        int baseZ = -masked;
        var baseLoc = new IntVec3(0, 0, baseZ);
        return baseLoc;
    }

    public override bool IsSolid(byte blockData)
    {
        Read(blockData, out var locked, out var open/*, out var part*/);
        return !open;
    }
    public override bool IsSolid(byte blockData, Vector3 withinBlock)
    {
        return this.IsSolid(blockData);
        //return this.IsSolid(cell);
    }
    public override float GetDensity(byte data, Vector3 global)
    {
        Read(data, out var locked, out var open/*, out var part*/);
        return open ? 0 : 1;
    }

    public override Icon GetIcon()
    {
        return new Icon(this.GetDefault());
    }
    public override IEnumerable<MaterialDef> GetEditorVariations()
    {
        return Def.Get<MaterialDef>().Where(m => m.Type == MaterialTypeDefOf.Stone || m.Type == MaterialTypeDefOf.Metal || m.Type == MaterialTypeDefOf.Wood);
    }
    
    public override void GetTooltip(Control tooltip, MapView viewport, IntVec3 global, IntVec3 face)
    {
        var map = viewport.Map;
        base.GetTooltip(tooltip, viewport, global, face);
        //var cell = map.GetCell(global);
        //var data = cell.BlockData;
        var data = viewport.Map.GetBlockData(global);
        var open = (data & 0x4) == 0x4;

        //Cell cell2 = map.GetCell(global);
        bool lastOpen = (data & 0x4) == 0x4;
        var locked = IsLocked(data);
        tooltip.AddControls(new Label(open ? "Open" : "Closed") { Location = tooltip.Controls.BottomLeft });
        tooltip.AddControls(new Label(locked ? "Locked" : "Unlocked") { Location = tooltip.Controls.BottomLeft });
    }

    public override AtlasDepthNormals.Node.Token GetDefault()
    {
        return Orientations[0];
    }
    public override AtlasDepthNormals.Node.Token GetToken(int variation, int orientation, int cameraRotation, byte data)
    {
        return Orientations[orientation];
    }
    internal override IEnumerable<(IntVec3 global, byte data)> GetFootprint(MapBase map, IntVec3 global, int orientation)
    {
        yield return (global, 0);
        yield return (global.Above, 0);
    }
    public static void Toggle(MapBase map, IntVec3 global)
    {
        var children = BlockDefOf.Door.Block.GetChildren(map, global).ToArray();

        if (children.Any(c => map.GetEntitiesAt(c).Count > 0))
            return;

        foreach (var g in children)
        {
            if (map.GetBlockDef(g) != BlockDefOf.Door)
                throw new Exception();
        }

        var data = map.GetBlockData(global);
        bool open = !IsOpen(data);

        if (open)
            data |= MaskOpen;
        else
            data ^= MaskOpen;

        MapEdit.Modify(
            MapEditContext.Simulation,
            map,
            children,
            data: data);

        $"[{map.Net}] door at {global} {(open ? "opened" : "closed")}".ToConsole();
    }
    public static void ToggleOld(MapBase map, IntVec3 global)
    {
        var children = BlockDefOf.Door.Block.GetChildren(map, global);
        var chunk = map.GetChunk(global);
        foreach (var g in children)
        {
            //var cell = map.GetCell(g);
            var index = g.ToCellIndex();
            var material = chunk.GetMaterial(index);
            var block = chunk.GetBlockDef(index);
            if (block != BlockDefOf.Door)
                throw new Exception();
            //var data = cell.BlockData;
            var data = chunk.GetBlockData(index);
            bool lastOpen = IsOpen(data);
            var open = !lastOpen;
            if (open)
                data |= MaskOpen;
            else
                data ^= MaskOpen;
            //chunk.SetBlockData(index, data);
            ////chunk.InvalidateSlice(g.Z); // this is called in invalidatecell right?
            //chunk.InvalidateCell(g); // to update light
            MapEditSystem.Paint(MapEditContext.Simulation, map, [g], BlockDefOf.Door, material, data, chunk.GetVariation(index), chunk.GetOrientation(index));
            $"[{map.Net}] door at {g} {(open ? "opened" : "closed")}".ToConsole();
        }

    }
    protected override Rectangle ParticleTextureRect => Orientations[0].Rectangle;
    //public override void Draw(MySpriteBatch sb, Vector4 screenBounds, Vector4 sunlight, Vector4 blocklight, Color fog, Color tint, float zoom, float depth, Cell cell)
    //{
    //    Read(cell.BlockData, out bool locked, out bool open, out int part);
    //    int ori = (cell.Orientation + (open ? 1 : 0)) % 4; // FASTER???
    //    sb.DrawBlock(Atlas.Texture, screenBounds, this.Variations[ori], zoom, fog, Color.White, sunlight, blocklight, depth, this);
    //}
    //public override void Draw(MySpriteBatch sb, Rectangle screenBounds, Vector4 sunlight, Vector4 blocklight, Color fog, Color tint, float zoom, float depth, Cell cell)
    //{
    //    Read(cell.BlockData, out bool locked, out bool open, out int part);
    //    int ori = (cell.Orientation + (open ? 1 : 0)) % 4; // FASTER???
    //    sb.DrawBlock(Atlas.Texture, screenBounds, this.Variations[ori], zoom, fog, Color.White, sunlight, blocklight, depth);
    //}

    public override void/*MyVertex[]*/ Draw(Canvas canvas, Chunk chunk, IntVec3 global, MapView view, Vector4 screenBounds, Vector4 sunlight, Vector4 blocklight, Color fog, Color tint, float depth, int variation, int orientation, byte data, MaterialDef mat)
    {
        Read(data, out bool locked, out bool open/*, out int part*/);
        int ori = orientation - view.Rotation + (open ? 1 : 0); // FASTER???
        if (ori < 0)
            ori += 4;
        else
            ori %= 4;
        /*return*/ canvas.Opaque.DrawBlock(Atlas.Texture, screenBounds, Orientations[ori], view.Zoom, fog, Color.White, sunlight, blocklight, depth, this, global);
    }
    public override void DrawPreview(MySpriteBatch sb, IntVec3 global, MapView view, Color tint, byte data, MaterialDef material, int variation = 0, int orientation = 0)
    {
        var token = Orientations[orientation];
        sb.DrawBlock(Atlas.Texture, global, token, view, Color.Transparent, tint, Vector4.One, Vector4.One);
        sb.DrawBlock(Atlas.Texture, global + IntVec3.UnitZ, token, view, Color.Transparent, tint, Vector4.One, Vector4.One);
        sb.DrawBlock(Atlas.Texture, global + IntVec3.UnitZ, token, view, Color.Transparent, tint, Vector4.One, Vector4.One);
    }
}
