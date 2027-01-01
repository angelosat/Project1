using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.AI.MetaRoles.Adventurer;
using Project1.Core.Blocks;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Rooms;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace Project1.Core.Rendering;

[EnsureStaticCtorCall]
internal static class ChunkRenderSystem
{
    internal static void InvalidateSlice(Chunk chunk, int z)
      => chunk.InvalidateSlice((byte)z);
}

internal class ChunkRenderer(Chunk chunk)
{
    readonly Chunk Chunk = chunk;
    //bool Dirty;
    //internal bool IsDirty => this.Dirty;
    //internal void InvalidateSlice(byte z)
    //{
    //    this.Slices[z].Valid = false;
    //    //this.InvalidateMesh();
    //}
    //internal void InvalidateMesh()
    //{
    //    this.Dirty = true;
    //}
    internal void Build(RenderContext ctx)
    {
        this.ValidateSlicesNew(ctx);
        //this.Dirty = false;
    }
    Slice[] Slices = new Slice[MapBase.MaxHeight];
    Stopwatch swBuildSlice = new();
    Stopwatch swCanvasAllocation = new();
    Stopwatch swClassification = new();
    Stopwatch swIsVisible = new();
    private (int x, int y) UpdateFrontmostXY(Camera cam)
    {
        int frontCellX = 0, frontCellY = 0;
        //var mapSizeInChunks = this.Map.GetSizeInChunks();
        var mapSizeInBlocks = this.Chunk.Map.Size.Blocks;
        switch ((int)cam.Rotation)
        {
            case 0:
                //frontCellX = frontCellY = mapSizeInChunks * Size - 1;
                frontCellX = frontCellY = mapSizeInBlocks - 1;
                break;
            case 1:
                //frontCellX = mapSizeInChunks * Size - 1;
                frontCellX = mapSizeInBlocks - 1;
                break;
            case 2:
                break;
            case 3:
                //frontCellY = mapSizeInChunks * Size - 1;
                frontCellY = mapSizeInBlocks - 1;
                break;
            default:
                break;
        }
        return (frontCellX, frontCellY);
    }

    internal void ValidateSlicesNew(RenderContext ctx)
    {
        if (ctx.Map != this.Chunk.Map)
            throw new Exception();
        var sw = Stopwatch.StartNew();
        var slicesBuilt = 0;
        var frontmost = UpdateFrontmostXY(ctx.Camera);
        foreach (var z in this.Chunk.DirtySlices)
        {
            var slice = this.Slices[z];
            if (slice is null)
            {
                slice = new Slice();
                this.Slices[z] = slice;
            }
            this.BuildSliceNew(slice, ctx, z, frontmost);
            slicesBuilt++;
        }
        this.Chunk.DirtySlices.Clear();
        sw.Stop();
    }
    internal void ValidateSlicesOld(RenderContext ctx)
    {
        if (ctx.Map != this.Chunk.Map)
            throw new Exception();
        var sw = Stopwatch.StartNew();
        var slicesBuilt = 0;
        var frontmost = UpdateFrontmostXY(ctx.Camera);
        var count = this.Slices.Length;
        for (int i = 0; i < count; i++)
        {
            var slice = this.Slices[i];
            if (slice is null)
            {
                slice = new Slice();
                this.Slices[i] = slice;
            }
            if (slice.Valid)
                continue;
            this.BuildSliceNew(slice, ctx, i, frontmost);
            slicesBuilt++;
            slice.Valid = true;
        }
        sw.Stop();
        //$"[chunk:{this.MapCoords}] {slicesBuilt} slices built in {sw.ElapsedMilliseconds} ms".ToConsole();
    }
    internal void BuildSliceNew(Slice slice, RenderContext ctx, int z, (int x, int y) frontCells)
    {
        swBuildSlice.Start();

        var map = this.Chunk.Map;
        var renderer = ctx.Renderer;
        var view = ctx.View;
        var gd = Game1.Instance.GraphicsDevice;

        swCanvasAllocation.Start();
        var canvas = new Canvas(gd, 0);
        var topCover = new Canvas(gd, 0);
        var frontCover = new Canvas(gd, 0);
        swCanvasAllocation.Stop();

        swClassification.Start();
        for (int i = 0; i < Chunk.Size; i++)
            for (int j = 0; j < Chunk.Size; j++)
            {
                var local = new IntVec3(i, j, z);
                var block = this.Chunk.GetBlock(local);
                var global = local.ToGlobal(this.Chunk); // TODO optimize
                var isair = block == BlockDefOf.Air.Block;

                // Designations
                if (isair && map.Town.ConstructionsManager.IsDesignatedConstruction(global))
                    renderer.DrawBlock(canvas, view, BlockDefOf.Designation.Block, this.Chunk, local);
                var index = Chunk.GetCellIndexInt(local);  // TODO optimize
                //var ismysterious = renderer.MysteriousBlocks && map.IsUndiscovered(global);
                var ismysterious = renderer.MysteriousBlocks && !this.Chunk.GetDiscovered(index);

                // Frontmost cells
                if (global.X == frontCells.x || global.Y == frontCells.y)
                {
                    if (ismysterious)
                        renderer.DrawUnknown(frontCover, view, this.Chunk, local);
                    else if (!isair)
                        renderer.DrawCell(frontCover, view, this.Chunk, local);
                }
                // Regular cells
                else
                {
                    if (ismysterious)
                        renderer.DrawUnknown(topCover, view, this.Chunk, local);
                    else if (!isair)
                    {
                        swIsVisible.Start();
                        bool isVisible = map.IsVisible(global);
                        swIsVisible.Stop();

                        if (!isVisible)
                            renderer.DrawCell(topCover, view, this.Chunk, local);
                        else
                            renderer.DrawCell(canvas, view, this.Chunk, local);
                    }
                }
            }
        swClassification.Stop();
        slice.Canvas = canvas;
        slice.Cover = topCover;
        slice.FrontCover = frontCover;
        swBuildSlice.Stop();
    }

    public void DrawOpaqueLayers(MapView view)
    {
        int foglvel = view.FogLevel;
        var drawlevel = view.GetMaxDrawLevel();
        var covers = view.DrawOcclusionCovers;
        covers = Game1.Renderer.DrawOcclusionCovers;
        var hideWalls = view.HideWalls;
        for (int i = foglvel; i <= drawlevel; i++)
        {
            var slice = this.Slices[i];
            slice.Canvas.Opaque.Draw();
            //if (i == drawlevel && covers)
            //    slice.Cover.Opaque.Draw();
            if (view.DrawOcclusionCovers)
            {
                slice.FrontCover.Opaque.Draw();

                if (i == drawlevel)
                    slice.Cover.Opaque.Draw();
            }
            if (!hideWalls)
                slice.Canvas.WallHidable.Draw();
            slice.Canvas.NonOpaque.Draw();
            //if (i == drawlevel && covers)
            //    slice.Cover.NonOpaque.Draw();
            if (view.DrawOcclusionCovers)
            {
                slice.FrontCover.NonOpaque.Draw();

                if (i == drawlevel)
                    slice.Cover.NonOpaque.Draw();
            }
        }
    }
    public void DrawTransparentLayers(Renderer renderer, MapView view, Effect effect)
    {
        //Coords.Iso(camera, this.MapCoords.X * Chunk.Size, this.MapCoords.Y * Chunk.Size, 0, out float x, out float y);
        //Coords.Rotate(camera, this.MapCoords.X, this.MapCoords.Y, out int rotx, out int roty);
        var coords = this.Chunk.MapCoords;
        view.Iso(coords.X * Chunk.Size, coords.Y * Chunk.Size, 0, out float x, out float y);
        view.Rotate(coords.X, coords.Y, out int rotx, out int roty);
        var world = Matrix.CreateTranslation(new Vector3(x, y, ((rotx + roty) * Chunk.Size)));
        effect.Parameters["World"].SetValue(world);
        effect.CurrentTechnique.Passes["Pass1"].Apply();
        // no need to apply pass?
        int foglvel = (int)Math.Max(0, view.LastZTarget - Renderer.FogZOffset - Renderer.FogFadeLength);
        //for (int i = foglvel; i <= renderer.MaxDrawZ; i++)
        //{
        //    var slice = this.Slices[i];
        //    slice.Canvas.Transparent.Draw();
        //    if (renderer.DrawZones)
        //        slice.Canvas.Designations.Draw();
        //}
        for (int i = foglvel; i <= renderer.MaxDrawZ; i++)
        {
            var slice = this.Slices[i];

            slice.Canvas.Transparent.Draw();

            if (renderer.DrawZones)
                slice.Canvas.Designations.Draw();

            if (view.DrawOcclusionCovers)
            {
                slice.FrontCover.Transparent.Draw();

                if (renderer.DrawZones)
                    slice.FrontCover.Designations.Draw();

                if (i == renderer.MaxDrawZ && !renderer.MysteriousBlocks)
                {
                    slice.Cover.Transparent.Draw();

                    if (renderer.DrawZones)
                        slice.Cover.Designations.Draw();
                }
            }
        }
        if (renderer.DrawOcclusionCovers && !renderer.MysteriousBlocks)
        {
            var slice = this.Slices[renderer.MaxDrawZ];
            slice.Cover.Transparent.Draw();
            if (renderer.DrawZones)
                slice.Cover.Designations.Draw();
        }
    }


    internal void MousePick(MapView view, Vector2 mouse, ref PickerResultNew result)
    {
        var best = result;
        var mousex = (int)mouse.X;
        var mousey = (int)mouse.Y;
        var chunkBounds = chunk.GetScreenBounds(view); // TODO: i already have this, cache it
        if (!chunkBounds.Contains(mousex, mousey))
            return;

        view.Iso(chunk.X * Chunk.Size, chunk.Y * Chunk.Size, 0, out float chunkx, out float chunky);
        var origin = view.Origin;
        var camera = view.Camera;
        var width = camera.Width;
        var height = camera.Height;
        var zoom = camera.Zoom;

        var rectw = (int)(Block.Width * zoom);
        var recth = (int)(Block.Height * zoom);
        var map = view.Map;
        chunkx -= origin.X;
        chunky -= origin.Y;

        var foglvl = view.FogLevel;
        var drawLevel = view.Settings.DrawLevel;
        for (int j = drawLevel; j >= foglvl; j--)
        {
            var slice = this.Slices[j];
            if (slice is null)
                continue;

            if (slice.Canvas is null)
                continue;

            PickCanvas(slice.Canvas);
            PickCanvas(slice.FrontCover);

            if (j == drawLevel)
                PickCanvas(slice.Cover);
            //var arrays = slice.Canvas.GetMouseoverableMeshes()
            //        .Concat(slice.FrontCover.GetMouseoverableMeshes());

            //if (j == drawLevel)
            //    arrays = arrays.Concat(slice.Cover.GetMouseoverableMeshes());

            //foreach (var array in arrays)
            //{
            //    var count = array.Length;
            //    for (int i = count - 4; i >= 0; i -= 4)
            //    {
            //        if (!EarlyOutMousePicking(zoom, array, i, mousex, mousey, chunkx, chunky, rectw, recth, out int rectx, out int recty, out Vector3 global))
            //            continue;

            //        //var intvec = global.ToCell();
            //        //var block = map.GetBlock(intvec);
            //        var cell = global.ToCell().ToCellIndex();
            //        var block = this.Chunk.GetBlock(cell);

            //        if (!block.IsTargetable(global))
            //            continue;

            //        //if (hidewalls)
            //        //{
            //        //    if (playerExists)
            //        //    {
            //        //        if (global.Z >= playerGlobal.Z)
            //        //        {
            //        //            if (global.X + global.Y > playerGlobal.X + playerGlobal.Y)
            //        //            {
            //        //                if (block.Opaque)
            //        //                {
            //        //                    //distance between mouse and center of screen normalized between -1,1
            //        //                    var dx = mousex - width / 2f;
            //        //                    var dy = mousey - height / 2f;
            //        //                    var d = new Vector2(dx, dy);
            //        //                    d.Y /= width / (float)height;
            //        //                    d /= new Vector2(width / 2f, height / 2f);
            //        //                    var l = d.LengthSquared();
            //        //                    if (l < radius)
            //        //                        continue;
            //        //                }
            //        //            }
            //        //        }
            //        //    }
            //        //}

            //        var xx = (int)((mousex - rectx) / zoom);
            //        var yy = (int)((mousey - recty) / zoom);
            //        if (!block.MouseMap.HitTestEarly(xx, yy))
            //            continue;

            //        view.Rotate(global.X, global.Y, out int rx, out int ry);

            //        var currentDepth = rx + ry + global.Z;

            //        //if (currentDepth > foundDepth)
            //        //{
            //        //    foundDepth = currentDepth;
            //        //    foundGlobal = global;
            //        //    foundMouse = mouse;
            //        //    foundRect = new Rectangle(rectx, recty, rectw, recth);
            //        //    foundBlock = block;
            //        //    found = true;
            //        //}

            //        if(currentDepth > result.Depth)
            //        {
            //            result = new(
            //                currentDepth,
            //                global,
            //                mouse,
            //                new Rectangle(rectx, recty, rectw, recth),
            //                block.BlockDef, 
            //                true
            //                );
            //        }
            //    }
            //}
        }
        result = best;
        void PickCanvas(Canvas canvas)
        {
            foreach (var array in canvas.GetMouseoverableMeshes())
            {
                var count = array.Length;

                for (int i = count - 4; i >= 0; i -= 4)
                {
                    if (!EarlyOutMousePicking(
                            zoom,
                            array,
                            i,
                            mousex,
                            mousey,
                            chunkx,
                            chunky,
                            rectw,
                            recth,
                            out int rectx,
                            out int recty,
                            out Vector3 global))
                    {
                        continue;
                    }

                    var intvec = global.ToCell();
                    var block = map.GetBlock(intvec);

                    if (!block.IsTargetable(global))
                        continue;

                    var xx = (int)((mousex - rectx) / zoom);
                    var yy = (int)((mousey - recty) / zoom);

                    if (!block.MouseMap.HitTestEarly(xx, yy))
                        continue;

                    view.Rotate(global.X, global.Y, out int rx, out int ry);

                    var currentDepth = rx + ry + global.Z;

                    if (currentDepth > best.Depth)
                    {
                        best = new(
                            currentDepth,
                            global,
                            mouse,
                            new Rectangle(rectx, recty, rectw, recth),
                            block.BlockDef,
                            true
                        );
                    }
                }
            }
        }
    }
    public static bool EarlyOutMousePicking(float zoom,
                                     MyVertex[] array,
                                     int i,
                                     float mousex,
                                     float mousey,
                                     float chunkx,
                                     float chunky,
                                     int rectw,
                                     int recth,
                                     out int rectx,
                                     out int recty,
                                     out Vector3 global)
    {
        rectx = recty = 0;
        var v = array[i];
        global = v.BlockCoords;
        var tl = v.Position;

        var br = array[i + 2].Position;
        if (br.X - tl.X == 0)
            return false;

        var xxx = tl.X + chunkx;
        rectx = (int)(xxx * zoom);
        if (mousex < rectx)
            return false;

        var yyy = tl.Y + chunky;
        recty = (int)(yyy * zoom);
        if (mousey < recty)
            return false;

        if (mousex >= rectx + rectw)
            return false;

        if (mousey >= recty + recth)
            return false;

        return true;
    }

}

public class Slice
{
    public Canvas Canvas;
    public Canvas Cover;
    public Canvas FrontCover;
    public MySpriteBatch Unknown;
    public bool Valid;
}

internal record struct PickerResultNew(float Depth, IntVec3 Global, Vector2 Mouse, Rectangle Rect, BlockDef Block, bool Found);
