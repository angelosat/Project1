using Microsoft.Xna.Framework;
using Project1.Core.Graphics;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Graphics;
using System;

namespace Project1.Core.Blocks;

sealed class BlockConstruction : Block
{
    public BlockConstruction()
        : base("Construction", solid: false, opaque: false)
    {
        this.HidingAdjacent = false;
        this.Variations.Add(Block.Atlas.Load("blocks/blockblueprint"));
    }
    public override bool IsStandableIn => false;
    internal override BlockEntity TryCreateNewBlockEntity(MapBase map, IntVec3 global, int orientation)
    {
        if (map.GetBlockEntity(global) is not BlockEntity existing || !existing.Comps.TryGetComp<BlockConstructionComp>(out _))
            throw new InvalidOperationException("Missing or unexpected block entity in construction block placement");
        return null;
    }
    public override void/*MyVertex[]*/ Draw(Canvas canvas, Chunk chunk, IntVec3 global, MapView view, Vector4 screenBounds, Vector4 sunlight, Vector4 blocklight, Color fog, Color tint, float depth, int variation, int orientation, byte data, MaterialDef mat)
    {
        var block = chunk.Map.GetBlockComp<BlockConstructionComp>(global).Block;
        block = BlockDefOf.Construction.Block;
        //AtlasDepthNormals.Node.Token token;
            //token = block.GetToken(view.Rotation, chunk.Map.GetCell(global));
        //var token = block.GetToken(view.Rotation, chunk.GetVariation(Chunk.GetCellIndex(global)));
        var token = block.GetToken(view.Rotation, chunk.Map, global);

        var color = Color.White;
        var targetMesh = canvas.Opaque;
        /*return*/ targetMesh.DrawBlock(Block.Atlas.Texture, screenBounds, token, view.Zoom, fog, color, sunlight, blocklight, depth, this, global);
    }
}
