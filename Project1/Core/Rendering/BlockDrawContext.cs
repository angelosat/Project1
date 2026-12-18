using Microsoft.Xna.Framework;
using Project1.Core.Graphics;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;

namespace Project1.Core.Rendering;

public readonly struct BlockDrawContext
{
    public readonly Canvas Canvas;
    public readonly Chunk Chunk;
    public readonly IntVec3 Position;
    public readonly MapView View;

    public readonly Vector4 ScreenBounds;
    public readonly Vector4 Sun;
    public readonly Vector4 Block;

    public readonly Color FinalFogColor;
    public readonly Color Tint;

    public readonly int Depth;
    public readonly int Variation;
    public readonly int Orientation;
    public readonly byte BlockData;
    public readonly MaterialDef Material;
    public readonly int Damage;

    public BlockDrawContext(
        Canvas canvas,
        Chunk chunk,
        IntVec3 position,
        MapView view,
        Vector4 screenBounds,
        Vector4 sun,
        Vector4 block,
        Color finalFogColor,
        Color tint,
        int depth,
        int variation,
        int orientation,
        byte blockData,
        MaterialDef material,
        int damage)
    {
        this.Canvas = canvas;
        this.Chunk = chunk;
        this.Position = position;
        this.View = view;
        this.ScreenBounds = screenBounds;
        this.Sun = sun;
        this.Block = block;
        this.FinalFogColor = finalFogColor;
        this.Tint = tint;
        this.Depth = depth;
        this.Variation = variation;
        this.Orientation = orientation;
        this.BlockData = blockData;
        this.Material = material;
        this.Damage = damage;
    }
}
