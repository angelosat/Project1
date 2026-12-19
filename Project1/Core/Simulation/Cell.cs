using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Blocks;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Linq;

namespace Project1.Core.Simulation;

public class Cell : Inspectable, ISlottable
{
    public Color? TooltipColor => null;

    public const int HitPointsMax = 4;

    public string Name => this.Block.LabelReadable;
    public Icon GetIcon()
    {
        return new Icon(this.Block.Variations.First());
    }
    public string GetCornerText()
    {
        return "";
    }
    public Color GetSlotColor()
    {
        return Color.White;
    }
    
    public void DrawUI(SpriteBatch sb, Vector2 pos)
    {
        this.Block.DrawUI(sb, pos, this.BlockData);
    }
    
    public static void Initialize()
    {

    }
    static readonly BitVector32.Section _orientation, _variation,_luminance, _blockData, _valid, _discovered, _originx, _originy, _originz, _damage;

    static Cell()
    {
        _valid = BitVector32.CreateSection(1); //1 bits
        _discovered = BitVector32.CreateSection(1, _valid); //1 bits
        _orientation = BitVector32.CreateSection(3, _discovered); //2 bits
        _variation = BitVector32.CreateSection(3, _orientation); //2 bits
        _luminance = BitVector32.CreateSection(15, _variation); //4 bits
        _blockData = BitVector32.CreateSection(15, _luminance); //4 bits // sum: 14bits
        _originx = BitVector32.CreateSection(2, _blockData); //2 bits // sum: 16bits
        _originy = BitVector32.CreateSection(2, _originx); //2 bits // sum: 18bits
        _originz = BitVector32.CreateSection(2, _originy); //2 bits // sum: 20bits
        _damage = BitVector32.CreateSection(HitPointsMax, _originz); //3 bits // sum: 23bits
    }

    public static IntVec3 GetOrigin(int data)
    {
        var vec = new BitVector32(data);
        return new(vec[_originx], vec[_originy], vec[_originz]);
    }

    public float HitPointsPercentage => this.HitPoints / (float)HitPointsMax;
    public int HitPoints
    {
        get
        {
            return HitPointsMax - this.Damage;
        }
        set
        {
            this.Damage = HitPointsMax - value;
        }
    }
    public int Damage
    {
        get
        {
            return this.Data[_damage];
        }
        set
        {
            this.Data[_damage] = value;
        }
    }
    public int OriginX
    {
        get
        {
            var val = this.Data[_originx];
            return val == 3 ? -1 : val; // because 3 == 0b11
        }
        set
        {
            if (value > 1 || value < -1)
                throw new Exception();
            this.Data[_originx] = value;// + 1;
        }
    }
    public int OriginY
    {
        get
        {
            var val = this.Data[_originy];
            return val == 3 ? -1 : val; // because 3 == 0b11
        }
        set
        {
            if (value > 1 || value < -1)
                throw new Exception();
            this.Data[_originy] = value;// + 1;
        }
    }
    public int OriginZ
    {
        get
        {
            var val = this.Data[_originz];
            return val == 3 ? -1 : val; // because 3 == 0b11
        }
        set
        {
            if (value > 1 || value < -1)
                throw new Exception();
            this.Data[_originz] = value;// + 1;
        }
    }
    public IntVec3 Origin
    {
        get => new(this.OriginX, this.OriginY, this.OriginZ);
        set
        {
            this.OriginX = value.X;
            this.OriginY = value.Y;
            this.OriginZ = value.Z;
        }
    }

    public static IntVec3 GetOrigin(MapBase map, IntVec3 current)
    {
        var source = map.GetCell(current).Origin;
        var handled = new HashSet<IntVec3>() { current };
        while (source != IntVec3.Zero)
        {
            current += source;
            if (handled.Contains(current))
                throw new Exception("loop detected in cell sources");
            handled.Add(current);
            source = map.GetCell(current).Origin;
        }
        return current;
    }

    public IEnumerable<IntVec3> GetParts(IntVec3 global)
    {
        return this.Block.GetChildren(this.Orientation).Select(v => v + global);
    }

    //public Block Block = BlockDefOf.Air.Block; // 4 bytes
    public Block Block
    {
        get => field;
        set => field = value;
    } = BlockDefOf.Air.Block;
    //public MaterialDef Material = MaterialDefOf.Air;
    public MaterialDef Material
    {
        get => field;
        set => field = value;
    } = MaterialDefOf.Air;
    public BitVector32 Data; // 4 bytes

    public Cell()
    {
    }

    public static IntVec3 FrontDefault = new(0, 1, 0);
    public IntVec3 Front => Coords.Rotate(FrontDefault, this.Orientation);// GetFront(this.Orientation);
    public IntVec3 Back => -this.Front;
    public override string LabelReadable => this.Block.LabelReadable;

    public byte BlockData
    {
        get
        {
            return (byte)this.Data[_blockData];
        }
        set
        {
            this.Data[_blockData] = value;
        }
    }
    public bool Opaque => this.Block.IsOpaque(this.BlockData);
    public int Orientation
    {
        get
        {
            return this.Data[_orientation];
        }
        set
        {
            this.Data[_orientation] = value;
        }
    }

    public bool IsRoomBorder => this.Block.IsRoomBorder;
    public byte Luminance
    {
        get => (byte)this.Data[_luminance];
        set => this.Data[_luminance] = value;
    }
    public float Fertility => this.Block.GetFertility(this);

    public bool IsSolid()
    {
        throw new NotImplementedException();
        //return this.Block.IsSolid(this);
    }
   

    internal IEnumerable<IntVec3> GetInteractionSpotLocal(MapBase map, IntVec3 global)
    {
        return this.Block.GetInteractionSpotsLocal(map, global, this.Orientation);
    }
    internal IEnumerable<IntVec3> GetInteractionSpots(MapBase map, IntVec3 global)
    {
        return this.Block.GetInteractionSpots(this, map, global);
    }
    public static IEnumerable<IntVec3> GetFreeInteractionSpots(MapBase map, IntVec3 global, Actor actor)
    {
        var interactionSpots = map.GetCell(global).GetInteractionSpots(map, global);
        return interactionSpots.Where(s => actor.CanStandInNew(s));
    }

    internal virtual IEnumerable<Control> GetSelectionInfo()
    {
        //container.AddControls(new BarNew(() => HitPointsMax, () => this.HitPoints) { Color = Color.CornflowerBlue, Format = "Hit Points: {0} / {1}" });
        yield return new BarNew(() => HitPointsMax, () => this.HitPoints) { Color = Color.CornflowerBlue, Format = "Hit Points: {0} / {1}" };
        yield return new GroupBox().AddControlsLineWrap(new LabelNew(this.Block.BlockDef), new LabelNew(this.Material));
    }
    internal float GetBlockHeight(Vector3 vec3)
    {
        var offset = vec3.ToBlock();
        return this.Block.GetHeight(this.BlockData, offset.X, offset.Y);
    }

    public IEnumerable<Control> GetTooltipControls()
    {
        yield return new Label(this.Block.GetName(this.BlockData));
    }
}
