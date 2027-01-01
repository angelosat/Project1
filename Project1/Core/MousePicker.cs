using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Input;
using Project1.Core.Rendering;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Input;
using Project1.Framework.UI;
using System.Linq;
using System.Windows.Forms;

namespace Project1.Core;

internal sealed class MousePicker
{
    public static bool BlockTargeting = true;

    public void Perform(MapView viewport, bool ignoreEntities = false)
    {
        var result = this.MousePicking(viewport, UIManager.Mouse, ignoreEntities);
        if (!result.HasValue)
            return;
        this.CreateMouseover(viewport, result.Value);
    }
    public PickerResult? MousePicking(MapView view, Vector2 mousePos, bool ignoreEntities = false)
    {
        var map = view.Map;
        var camera = view.Camera;
        var width = camera.Width;
        var height = camera.Height;
        var zoom = camera.Zoom;
        var origin = view.Origin;
        //var renderer = ctx.Renderer;
        var visibleChunks = map.GetActiveChunks().Values.Where(ch => view.Viewport.Intersects(ch.GetScreenBounds(view)));
        if (!(ignoreEntities || Controller.IsBlockTargeting()))
        {
            foreach (var chunk in visibleChunks)
                chunk.HitTestEntities(view);
            //return null;
        }
        /// uncomment this to prefer targetting entities even when they are behind blocks
        //if (Controller.Instance.MouseoverNext.Object is not null)
        //    return;

        if (!BlockTargeting)
            return null;

        var controller = Controller.Instance;
        var hidewalls = Engine.HideWalls;
        var actor = map.Net.GetPlayer()?.ControllingEntity;
        var playerExists = actor != null;
        var playerGlobal = playerExists ? actor.Global : default;
        var radius = .01f * camera.Zoom * camera.Zoom; //occlusion radius
        var found = false;
        var foundDepth = float.MinValue;
        var foundGlobal = Vector3.Zero;
        var foundMouse = Vector2.Zero;
        Block foundBlock;
        var foundRect = Rectangle.Empty;
        //var camx = camera.Coordinates.X - (width / 2f) / zoom;
        //var camy = camera.Coordinates.Y - (height / 2f) / zoom;
        var mouse = mousePos;// UIManager.Mouse;
        var mousex = (int)mouse.X;
        var mousey = (int)mouse.Y;
        var behind = InputState.IsKeyDown(Keys.Menu);

        var rectw = (int)(Block.Width * zoom);
        var recth = (int)(Block.Height * zoom);
        var pickerResult = new PickerResultNew() { Depth = int.MinValue };

        foreach (var chunk in visibleChunks)
            Game1.Renderer.MousePicking(chunk, view, mouse, ref pickerResult);

        if (pickerResult.Found)
        {
            // create mouseover anyway even if air in case of undiscovered area? or check drawunknownblocks?
            //return new(map, foundGlobal, foundRect, foundMouse, behind);
            return new(map, pickerResult.Global, pickerResult.Rect, pickerResult.Mouse, behind);
        }
        return null;
    }

    public void CreateMouseover(MapView view, PickerResult result)
    {
        var point = result.Point;
        var camera = view.Camera;
        var global = result.Global;
        var map = view.Map;
        var rect = result.Rect;
        var zoom = camera.Zoom;
        var behind = result.Behind;
        var rotation = camera.Rotation;
        /// uncomment this to prefer targetting entities even when they are behind blocks
        /// i also call this at the start of the mouspicking method, no need to call it here too
        //if (Controller.Instance.MouseoverNext.Object != null)
        //    return;
        if (Controller.Instance.MouseoverNext.Object is InteractionTarget target && target.Object is Entity obj)
            if (view.GetDrawDepthSimple(obj.CellIfSpawned.Value) > view.GetDrawDepthSimple(global)) // HACK
                return;

        var cellPos = global.ToCell();
        if (!map.TryGetAllInt(cellPos.X, cellPos.Y, cellPos.Z, out var chunk, out int index))
            return;

        var uvCoords = new Vector2((point.X - rect.X) / zoom, (point.Y - rect.Y) / zoom);
        var block = chunk.GetBlock(index);
        //int faceIndex = (int)uvCoords.Y * cell.Block.MouseMap.Texture.Width + (int)uvCoords.X;
        int faceIndex = (int)uvCoords.Y * block.MouseMap.Texture.Width + (int)uvCoords.X;

        // find block coordinates
        //var sample = cell.Block.UV[faceIndex];
        var sample = block.UV[faceIndex];
        float u = sample.R / 255f;
        float v = sample.G / 255f;
        float w = sample.B / 255f;
        var precise = new Vector3(u, v, w);// Vector3.Zero;
        precise.X -= 0.5f;
        precise.Y -= 0.5f; // compensate for (0,0) being at the center of the block

        //cell.Block.MouseMap.HitTest(behind, (int)uvCoords.X, (int)uvCoords.Y, out Vector3 vec);
        block.MouseMap.HitTest(behind, (int)uvCoords.X, (int)uvCoords.Y, out Vector3 vec);

        // comment these lines if i want to select blocks even if mouseover face is inaccessible
        //if (!Cell.CheckFace(this, cell, vec))
        //    return;

        //Coords.Rotate((int)rotation, vec, out Vector3 rotVec);
        view.Rotate(vec, out Vector3 rotVec);
        precise = precise.Rotate(-rotation);
        // TODO: find more elegant way to do this
        if (rotVec == Vector3.UnitX || rotVec == -Vector3.UnitX)
            precise.X = 0;
        else if (rotVec == Vector3.UnitY || rotVec == -Vector3.UnitY)
            precise.Y = 0;
        else if (rotVec == Vector3.UnitZ || rotVec == -Vector3.UnitZ)
            precise.Z = 0;
        //var depth = global.GetDrawDepth(map, camera);
        var depth = view.GetDrawDepth(global);
        Controller.SetMouseoverBlock(depth, map, global, rotVec, precise);
    }
}
record struct PickerResult(MapBase Map, Vector3 Global, Rectangle Rect, Vector2 Point, bool Behind);
