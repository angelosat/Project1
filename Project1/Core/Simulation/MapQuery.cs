using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Helpers;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.Simulation
{
    public record struct CellView(Chunk Chunk, int Index);
    public record MapQuery(MapBase Map, IntVec3 Global)
    {
        //readonly IntVec3Local Local = Global.ToLocal();
        readonly int CellIndex = Global.ToCellIndex();
        readonly Chunk Chunk = Map.GetChunk(Global);
        public Block Block => this.Chunk.GetBlock(this.CellIndex);
        public MaterialDef Material => this.Chunk.GetMaterial(this.CellIndex);
   
        public IEnumerable<Entity> GetEntities() => this.Map.GetEntitiesAt(this.Global);
        
        public BlockEntity GetBlockEntity() => this.Map.GetBlockEntity(this.Global);
        public IEnumerable<(IntVec3 cell, byte data)> GetBlockFootprint()
        {
            //var cell = this.GetCell();
            var block = this.Chunk.GetBlockDef(this.CellIndex);
            var orientation = this.Chunk.GetOrientation(this.CellIndex);
            return block.Block.GetFootprint(this.Map, this.Global, orientation);
        }
        public CellQuery CellQuery => new(this.Chunk, this.Global);
    }
    public record struct MapQuerySnapshot(List<Entity> Entities, Cell Cell, BlockEntity BlockEntity) { }

    //public record struct CellPositionData(IntVec3 Global)
    //{
    //    public IntVec3Local Local = Global.ToLocal();
    //    public CellId Index = Chunk.GetCellIndex(Global);
    //}
}
