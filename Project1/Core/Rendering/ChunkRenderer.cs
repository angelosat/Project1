using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Blocks;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Diagnostics;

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
}
public class Slice
{
    public Canvas Canvas;
    public Canvas Cover;
    public Canvas FrontCover;
    public MySpriteBatch Unknown;
    public bool Valid;
}