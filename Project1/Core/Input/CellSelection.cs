using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;
using System.Collections.Generic;

namespace Project1.Core.Input
{
    public record struct CellSelection(MapBase Map, IntVec3 Global, IntVec3 Face = default) : ISelectable
    {
        //Cell _cell;
        BlockEntity _blockEntity;
        //public Cell Cell => this._cell ??= this.Map.GetCell(this.Global);
        //public Block Block => this.Cell.Block;
        public int Index = Global.ToCellIndex();
        public Chunk Chunk => field ??= Map.GetChunk(Global);
        public Block Block => field ??= this.Chunk.GetBlockDef(this.Index).Block;
        public BlockEntity BlockEntity => this._blockEntity ??= this.Map.GetBlockEntity(this.Global);

        public readonly InteractionTarget ToTarget() => new(this.Map, this.Global);

        public readonly string Name => $"Cell {Global}";

        public readonly bool Exists => this.Map.Contains(this.Global);

        readonly Vector3 ISelectable.Global => this.Global;

        public IEnumerable<(string label, Type type)> GetInspectorTabs()
        {
            foreach (var i in this.Block.GetSelectionTabs())
                yield return i;
        }

        public IEnumerable<Control> GetSelectionDetails()
        {
            throw new NotImplementedException();
        }

        public IEnumerable<Control> GetInspectorControls()
        {
            var chunk = this.Chunk;
            var index = this.Index;
            yield return new BarNew(() => Cell.HitPointsMax, () => chunk.GetHitPoints(index)) { Color = Color.CornflowerBlue, Format = "Hit Points: {0} / {1}" };
            yield return new GroupBox().AddControlsLineWrap(new LabelNew(this.Block.BlockDef), new LabelNew(chunk.GetMaterial(index)));
            //foreach (var ctrl in this.Cell.GetSelectionInfo())
            //    yield return ctrl;
        }
        public IEnumerable<IconButton> GetMiniButtons()
        {
            yield break;
        }
    }
}
