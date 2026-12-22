using Microsoft.Xna.Framework;
using Project1.Core.Construction;
using Project1.Core.Graphics;
using Project1.Core.Legacy.Crafting;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Blocks;

class BlockWindow : Block
{
    AtlasDepthNormals.Node.Token[][][] PartsSeparate;
    
    public BlockWindow()
        : base("Window", opaque: false)
    {
        this.HidingAdjacent = false;
        this.PartsSeparate = 
            [ 
                [
                    [
                        Atlas.Load("blocks/windows/windowframebottom", BlockDepthMap, NormalMap),
                        Atlas.Load("blocks/windows/glassbottom", BlockDepthMap, NormalMap)],
                    [
                        Atlas.Load("blocks/windows/windowframebottom2", BlockDepthMap, NormalMap),
                        Atlas.Load("blocks/windows/glassbottom2", BlockDepthMap, NormalMap)]],
                [
                    [
                        Atlas.Load("blocks/windows/windowframetop", BlockDepthMap, NormalMap),
                        Atlas.Load("blocks/windows/glasstop", BlockDepthMap, NormalMap)],
                    [
                        Atlas.Load("blocks/windows/windowframetop2", BlockDepthMap, NormalMap),
                        Atlas.Load("blocks/windows/glasstop2", BlockDepthMap, NormalMap)]]
        ];

        this.Variations.Add(this.PartsSeparate.First().First().First());
        this.BuildProperties.Category = ConstructionCategoryDefOf.Doors;
        this.Ingredient = new Ingredient(amount: 4).IsBuildingMaterial();
        this.Size = new(1, 1, 2);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="part">0: bottom part, 1: top part</param>
    /// <returns></returns>
    static byte GetData(int part)
    {
        if (part != 0 && part != 1)
            throw new ArgumentException();
        return (byte)part;
    }

    static int GetPartIndex(byte data)
    {
        return data;
    }

    //internal override void OnPlaced(MapBase map, IntVec3 global, MaterialDef material, byte data, int variation, int orientation, bool notify = true)
    //{
    //    base.OnPlaced(map, global, material, GetData(0), variation, orientation);
    //    base.OnPlaced(map, global + IntVec3.UnitZ, material, GetData(1), variation, orientation, notify);
    //}

    internal override IEnumerable<(IntVec3 global, byte data)> GetFootprint(MapBase map, IntVec3 global, int orientation)
    {
        yield return (global, GetData(0));
        yield return (global + IntVec3.UnitZ, GetData(1));
    }

    public override void DrawPreview(MySpriteBatch sb, IntVec3 global, MapView view, byte data, MaterialDef material, int variation = 0, int orientation = 0)
    {
        var orientationindex = (int)(orientation + view.Rotation) % 2;
        var bottom = this.PartsSeparate[0][orientationindex][0];
        var top = this.PartsSeparate[1][orientationindex][0];
        sb.DrawBlock(Block.Atlas.Texture, global, bottom, view, Color.Transparent, Color.White * 0.5f, Vector4.One, Vector4.One);
        sb.DrawBlock(Block.Atlas.Texture, global + IntVec3.UnitZ, top, view, Color.Transparent, Color.White * 0.5f, Vector4.One, Vector4.One);
    }

    public override void/*MyVertex[]*/ Draw(Canvas canvas, Chunk chunk, IntVec3 global, MapView view, Vector4 screenBounds, Vector4 sunlight, Vector4 blocklight, Color fog, Color tint, float depth, int variation, int orientation, byte data, MaterialDef mat)
    {
        //15 18 65
        //sunlight 255 16 239(159?) 255
        //blocklight .0625 1

        //15 20 65
        //sunlight 255 16 239(191?) 255
        //blocklight .0625 1

        //15 18 66
        //sunlight 255 16 16 255
        //blocklight .0625 1

        //15 20 66
        //sunlight255 16 16 255
        //blocklight .0625 1

        var partindex = GetPartIndex(data);
        var orientationindex = (orientation + view.Rotation) % 2;
        var parts = this.PartsSeparate[partindex][orientationindex];
        var frame = parts[0];
        var glass = parts[1];
        canvas.Opaque.DrawBlock(Block.Atlas.Texture, screenBounds, frame, view.Zoom, fog, Color.White, sunlight, blocklight, depth, this, global);
        /*return*/ canvas.Transparent.DrawBlock(Block.Atlas.Texture, screenBounds, glass, view.Zoom, fog, Color.White, sunlight, blocklight, depth, this, global);
    }
}
