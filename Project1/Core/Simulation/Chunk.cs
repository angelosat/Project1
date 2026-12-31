using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Networking;
using Project1.Core.Rendering;
using Project1.Core.Screens;
using Project1.Core.Simulation.Lighting;
using Project1.Core.Systems.Materials;
using Project1.Core.Towns.Terrain;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Project1.Core.Simulation;

public sealed class Chunk : Inspectable
{
    public const int BlockHitPointsMax = 4;
    static readonly BitVector32.Section _valid = BitVector32.CreateSection(1); //1 bits
    static readonly int _validMask = _valid.Mask << _valid.Offset;

    static readonly BitVector32.Section _discovered = BitVector32.CreateSection(1, _valid); //1 bits
    static readonly int _discoveredMask = _discovered.Mask << _discovered.Offset;
    static readonly BitVector32.Section _orientation = BitVector32.CreateSection(3, _discovered); //2 bits
    static readonly int _orientationMask = _orientation.Mask << _orientation.Offset;

    static readonly BitVector32.Section _variation = BitVector32.CreateSection(3, _orientation); //2 bits
    static readonly int _variationMask = _variation.Mask << _variation.Offset;

    static readonly BitVector32.Section _luminance = BitVector32.CreateSection(15, _variation); //4 bits
    static readonly int _luminanceMask = _luminance.Mask << _luminance.Offset;

    static readonly BitVector32.Section _blockData = BitVector32.CreateSection(15, _luminance); //4 bits // sum: 14bits
    static readonly int _blockDataMask = _blockData.Mask << _blockData.Offset;

    static readonly BitVector32.Section _originx = BitVector32.CreateSection(2, _blockData); //2 bits // sum: 16bits
    static readonly int _originxMask = _originx.Mask << _originx.Offset;

    static readonly BitVector32.Section _originy = BitVector32.CreateSection(2, _originx); //2 bits // sum: 18bits
    static readonly int _originyMask = _originy.Mask << _originy.Offset;

    static readonly BitVector32.Section _originz = BitVector32.CreateSection(2, _originy); //2 bits // sum: 20bits
    static readonly int _originzMask = _originz.Mask << _originz.Offset;

    static readonly BitVector32.Section _damage = BitVector32.CreateSection(BlockHitPointsMax, _originz); //3 bits // sum: 23bits
    static readonly int _damageMask = _damage.Mask << _damage.Offset;

    //private bool SetCellValue(CellId index, BitVector32.Section section, int value, bool invalidate = false)
    //private bool SetCellValue(int index, BitVector32.Section section, int value, bool invalidate = false)
    //{
    //    var data = new BitVector32(this.Data[index]);

    //    if (data[section] == value)
    //        return false;

    //    data[section] = value;
    //    this.Data[index] = data.Data;
    //    if(invalidate)
    //        this.InvalidateFinal(GetLocalFromIndex(index));
    //    return true;
    //}
    private bool SetCellValue(int index, int mask, int offset, int value, bool invalidate = false)
    {
        int data = this.Data[index];
        int updated = (data & ~mask) | ((value << offset) & mask);

        if (data == updated)
            return false;

        this.Data[index] = updated;

        if (invalidate)
            this.InvalidateFinal(GetLocalFromIndex(index));

        return true;
    }
    private bool SetCellValue(int index, BitVector32.Section section, int value, bool invalidate = false)
    {
        int data = this.Data[index];
        int mask = section.Mask << section.Offset;
        int updated = (data & ~mask) | ((value & section.Mask) << section.Offset);

        if (data == updated)
            return false;

        this.Data[index] = updated;

        if (invalidate)
            this.InvalidateFinal(GetLocalFromIndex(index));

        return true;
    }
    internal void SetOrientation(int index, int value)
    => this.SetCellValue(index, _orientationMask, _orientation.Offset, value);

    internal void SetVariation(int index, int value)
        => this.SetCellValue(index, _variationMask, _variation.Offset, value);

    internal void SetLuminance(int index, byte value)
        => this.SetCellValue(index, _luminanceMask, _luminance.Offset, value);

    internal void SetBlockData(int index, byte value)
        => this.SetCellValue(index, _blockDataMask, _blockData.Offset, value);

    //internal void SetDiscovered(CellId index, bool value, bool invalidate)
    //    => this.SetCellValue(index, _discovered, value ? 1 : 0, invalidate);
    internal void SetDiscovered(int index, bool value, bool invalidate = false)
     => this.SetCellValue(index, _discoveredMask, _discovered.Offset, value ? 1 : 0, invalidate);

    internal void SetDamage(CellId index, int value)
        => this.SetCellValue(index, _damageMask, _damage.Offset, value);

    internal void SetValid(CellId index, bool value)
        => this.SetCellValue(index, _validMask, _valid.Offset, value ? 1 : 0);

    private static int EncodeOriginOffset(int value)
    => value == -1 ? 3 : value;

    private static int DecodeOriginOffset(int value)
        => value == 3 ? -1 : value;
    internal void SetOrigin(int index, IntVec3 origin)
    {
        if (origin.X < -1 || origin.X > 1 ||
            origin.Y < -1 || origin.Y > 1 ||
            origin.Z < -1 || origin.Z > 1)
            throw new ArgumentOutOfRangeException(nameof(origin));

        int data = this.Data[index];

        int x = EncodeOriginOffset(origin.X) << _originx.Offset;
        int y = EncodeOriginOffset(origin.Y) << _originy.Offset;
        int z = EncodeOriginOffset(origin.Z) << _originz.Offset;

        int updated = (data & ~(_originxMask | _originyMask | _originzMask))
                    | (x & _originxMask)
                    | (y & _originyMask)
                    | (z & _originzMask);

        if (data == updated)
            return;

        this.Data[index] = updated;
    }
    //internal void SetOrigin(int index, IntVec3 origin)
    //{
    //    if (origin.X < -1 || origin.X > 1 ||
    //        origin.Y < -1 || origin.Y > 1 ||
    //        origin.Z < -1 || origin.Z > 1)
    //        throw new ArgumentOutOfRangeException(nameof(origin));

    //    int data = this.Data[index];

    //    if (((data >> _originx.Offset) & _originx.Mask) == EncodeOriginOffset(origin.X) &&
    //        ((data >> _originy.Offset) & _originy.Mask) == EncodeOriginOffset(origin.Y) &&
    //        ((data >> _originz.Offset) & _originz.Mask) == EncodeOriginOffset(origin.Z))
    //        return;

    //    var bits = new BitVector32(data);
    //    bits[_originx] = origin.X;
    //    bits[_originy] = origin.Y;
    //    bits[_originz] = origin.Z;

    //    this.Data[index] = bits.Data;
    //}

    //internal IntVec3 GetOriginOffset(int index)
    //{
    //    int data = this.Data[index];

    //    return new IntVec3(
    //        DecodeOriginOffset((data >> _originx.Offset) & _originx.Mask),
    //        DecodeOriginOffset((data >> _originy.Offset) & _originy.Mask),
    //        DecodeOriginOffset((data >> _originz.Offset) & _originz.Mask));
    //}
    internal IntVec3 GetOriginOffset(int index)
    {
        int data = this.Data[index];

        return new IntVec3(
            DecodeOriginOffset((data & _originxMask) >> _originx.Offset),
            DecodeOriginOffset((data & _originyMask) >> _originy.Offset),
            DecodeOriginOffset((data & _originzMask) >> _originz.Offset));
    }

    internal bool GetValid(CellId index)
        => new BitVector32(this.Data[index])[_valid] == 1;

    internal bool GetDiscovered(int index)
        //=> (this.Data[index] & _discoveredMask) != 0;
        => CellData.GetDiscovered(this.Data[index]);

    internal int GetOrientation(int index)
        //=> new BitVector32(this.CellData[index])[_orientation];
        //=> ((this.Data[index] >> _orientation.Offset) & _orientation.Mask);
        => CellData.GetOrientation(this.Data[index]);

    internal int GetVariation(int index)
        //=> new BitVector32(this.CellData[index])[_variation];
        //=> ((this.Data[index] >> _variation.Offset) & _variation.Mask);
        => CellData.GetVariation(this.Data[index]);


    internal byte GetLuminance(int index)
        //=> (byte)new BitVector32(this.CellData[index])[_luminance];
        //=> (byte)((this.Data[index] >> _luminance.Offset) & _luminance.Mask);
        => CellData.GetLuminance(this.Data[index]);

    internal byte GetBlockData(int index)
        //=> (byte)((this.Data[index] >> _blockData.Offset) & _blockData.Mask);
        => CellData.GetBlockData(this.Data[index]);

    internal int GetDamage(int index)
        //=> new BitVector32(this.CellData[index])[_damage];
        //=> (byte)((this.Data[index] >> _damage.Offset) & _damage.Mask);
        => CellData.GetDamage(this.Data[index]);

    internal int GetHitPoints(int index)
        => Cell.HitPointsMax - this.GetDamage(index);

    internal void SetHitPoints(int index, int value)
        => this.SetDamage(index, Cell.HitPointsMax - value);

    
    //internal IntVec3 GetOriginOffset(int index)
    //{
    //    var data = new BitVector32(this.CellData[index]);

    //    return new IntVec3(
    //        data[_originx],
    //        data[_originy],
    //        data[_originz]);
    //}

    internal IntVec3 GetOrigin(int index, IntVec3 current)
    {
        var source = this.GetOriginOffset(index);
        var handled = new HashSet<IntVec3>() { current };
        while (source != IntVec3.Zero)
        {
            current += source;
            if (handled.Contains(current))
                throw new Exception("loop detected in cell sources");
            handled.Add(current);
            source = this.Map.GetCellOriginOffset(current);
        }
        return current;
    }

    public IEnumerable<IntVec3> GetParts(int index, IntVec3 source)
    {
        var block = this.GetBlockDef(index);
        var orientation = this.GetOrientation(index);
        return block.Block.GetChildren(orientation).Select(v => v + source);
    }

    public float GetBlockHeight(int index, Vector3 blockCoords)
    {
        var block = this.GetBlockDef(index);
        var data = this.GetBlockData(index);
        return block.Block.GetHeight(data, blockCoords.X, blockCoords.Y);
    }

    //internal bool IsOpaque(CellId cellIndex)
    //{
    //    var data = this.GetBlockData(cellIndex);
    //    var block = this.GetBlock(cellIndex);
    //    var isOpaque = block.IsOpaque(data);
    //    return isOpaque;
    //}
    //internal bool IsOpaque(CellId cellIndex)
    //=> this.GetBlock(cellIndex).IsOpaque(this.GetBlockData(cellIndex));
    internal bool IsOpaque(int index)
    {
        var block = this.BlockDefs[index].Block;
        byte blockData = (byte)(
            (this.Data[index] >> _blockData.Offset)
            & _blockData.Mask);

        return block.IsOpaque(blockData);
    }
    internal int GetData(int index)
    => this.Data[index];
    //internal void SetValid(CellId index, bool value)
    //=> this.SetCellValue(index, _valid, value ? 1 : 0);

    //internal void SetDiscovered(CellId index, bool value)
    //{
    //    int oldValue = this.CellData[index];
    //    this.SetCellValue(index, _discovered, value ? 1 : 0);

    //    if (oldValue != this.CellData[index])
    //        this.InvalidateFinal(GetLocalFromIndex(index));
    //}

    //internal void SetOrientation(CellId index, int value)
    //{
    //    int oldValue = this.CellData[index];
    //    this.SetCellValue(index, _orientation, value);

    //    if (oldValue != this.CellData[index])
    //        this.InvalidateFinal(GetLocalFromIndex(index));
    //}

    //internal void SetVariation(CellId index, int value)
    //{
    //    int oldValue = this.CellData[index];
    //    this.SetCellValue(index, _variation, value);

    //    if (oldValue != this.CellData[index])
    //        this.InvalidateFinal(GetLocalFromIndex(index));
    //}

    //internal void SetLuminance(CellId index, byte value)
    //{
    //    int oldValue = this.CellData[index];
    //    this.SetCellValue(index, _luminance, value);

    //    if (oldValue != this.CellData[index])
    //        this.InvalidateFinal(GetLocalFromIndex(index));
    //}

    //internal void SetBlockData(CellId index, byte value)
    //{
    //    int oldValue = this.CellData[index];
    //    this.SetCellValue(index, _blockData, value);

    //    if (oldValue != this.CellData[index])
    //        this.InvalidateFinal(GetLocalFromIndex(index));
    //}

    //internal void SetDamage(CellId index, int value)
    //    => this.SetCellValue(index, _damage, value);

    //internal void SetOrigin(CellId index, IntVec3 origin)
    //{
    //    var data = new BitVector32(this.CellData[index]);

    //    data[_originx] = origin.X;
    //    data[_originy] = origin.Y;
    //    data[_originz] = origin.Z;

    //    this.CellData[index] = data.Data;
    //}

    public const int Size = 16;

    public const int SizeSquared = Size * Size;

    static readonly float BlockTokenDrawThreshold = Ticks.FromSeconds(2);

    public static readonly int Volume = Size * Size * MapBase.MaxHeight;

    IntVec3[] _RandomOrderedCells;

    readonly BlockDamageSystem BlockDamageSystem;

    readonly Dictionary<IntVec3, BlockEntity> BlockEntitiesByOrigin = [];
    readonly Dictionary<IntVec3, IntVec3> BlockEntitiesByPosition = [];

    readonly HashSet<PositionQuery> CellsToValidate = [];

    readonly List<ChunkController> Controllers = [];

    HashSet<IntVec2> DirtyHeightmapColumns = [];

    //readonly Dictionary<IntVec3Local, LightToken> LightCache = [];
    readonly Dictionary<int, LightToken> LightCache = [];

    public Vector2 bottomRight;

    public Canvas Canvas;

    [InspectorHidden]
    public BlockDef[] BlockDefs = new BlockDef[Volume];

    [InspectorHidden]
    public MaterialDef[] Materials = new MaterialDef[Volume];

    [InspectorHidden]
    public int[] Data = new int[Volume];

    public bool ChunkBoundariesUpdated = true;

    public bool EdgesValid = false;

    public readonly List<Entity> Entities = [];

    int[] HeightMap = new int[Chunk.Size * Chunk.Size];
    //public int[][] HeightMap;


    //public Light[] Light = new Light[Volume];
    public byte[] SkyLight = new byte[Volume];
    public byte[] BlockLight = new byte[Volume];

    public bool LightValid = false;

    public MapBase Map;

    public int RectHeight;

    [InspectorHidden]
    public Slice[] Slices = new Slice[128];

    public IntVec2 Start;

    public bool Valid;

    public int X, Y;

    Chunk()
    {
        for (int i = 0; i < MapBase.MaxHeight; i++)
            this.Slices[i] = new Slice();
        this.BlockDamageSystem = new(this);
        //this.Controllers.Add(new FloraController(this));
        //this.Controllers.Add(new FlowerController(this));
        //this.Controllers.Add(new GrassController(this));
        Array.Fill(this.Materials, MaterialDefOf.Air);
    }

    Chunk(Vector2 pos)
        : this()
    {
        this.MapCoords = pos;
    }

    public Chunk(MapBase map, Vector2 pos)
        : this()
    {
        this.Map = map;
        this.MapCoords = pos;
        this.InitCells();
    }

    private void DrawBlockTokens(SpriteBatch sb, MapView viewport)
    {
        this.BlockDamageSystem.DrawBlockTokens(sb, viewport);
    }
    private void InvalidateFinal(IntVec3Local local)
    {
        this.InvalidateCellAndLight(local);
        this.InvalidateSlice(local.Z);
        this.Map.Events.Post(new CellsInvalidatedEvent(this.Map, [local.ToGlobal(this)]));
    }

    public static long LightCacheInvalidationTicks;
    public static long LightCacheInvalidationCount;
    public static long LightCacheSuccessfulRemovals;

    public static void ResetLightCacheStats()
    {
        LightCacheInvalidationTicks = 0;
        LightCacheInvalidationCount = 0;
        LightCacheSuccessfulRemovals = 0;
    }
    public static void PrintLightCacheStats()
    {
        double ms = LightCacheInvalidationTicks * 1000.0 / Stopwatch.Frequency;

        /*Console.WriteLine*/(
            $"Light cache invalidations: {LightCacheInvalidationCount:N0}, " +
            $"successful: {LightCacheSuccessfulRemovals:N0}, " +
            $"time: {ms:N1} ms").ToConsole();
    }
    void InvalidateLightCache(IntVec3Local local)
    {
        long start = Stopwatch.GetTimestamp();
        var cellId = GetCellIndex(local);
        bool removed = this.LightCache.Remove(cellId);

        LightCacheInvalidationTicks += Stopwatch.GetTimestamp() - start;
        LightCacheInvalidationCount++;

        if (removed)
            LightCacheSuccessfulRemovals++;
    }
    //void InvalidateLightCache(IntVec3Local local)
    //    => this.LightCache.Remove(local);

    PositionQuery QueryPosition(IntVec3Local local)
    {
        var global = local.ToGlobal(this);
        var index = Chunk.GetCellIndex(local);
        return new() { Local = local, Chunk = this, /*Cell = this.GetLocalCell(index),*/ CellIndex = index, Global = global, GlobalCellId = global.Index };
    }

    private (int x, int y) UpdateFrontmostXY(Camera cam)
    {
        int frontCellX = 0, frontCellY = 0;
        //var mapSizeInChunks = this.Map.GetSizeInChunks();
        var mapSizeInBlocks = this.Map.Size.Blocks;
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

    IntVec3[] RandomOrderedCells
    {
        get
        {
            if (this._RandomOrderedCells is null)
            {
                var allPositions = new BoundingBox(IntVec3.Zero, new IntVec3(Chunk.Size - 1, Chunk.Size - 1, MapBase.MaxHeight - 1)).GetBoxIntVec3Lazy();
                var array = allPositions.ToArray();
                array.Shuffle(this.Map.Random);
                this._RandomOrderedCells = array;
            }
            return this._RandomOrderedCells;
        }
    }

    internal void ApplyBlockWork(IntVec3Local local, int work)
    {
        var result = this.BlockDamageSystem.ApplyDamage(local, work);
        if (result != BlockHealthToken.BlockDamageResult.NoChange)
            this.InvalidateSlice(local.Z);
        switch (result)
        {
            case BlockHealthToken.BlockDamageResult.DamageLevelChanged:
                this.InvalidateSlice(local.Z);
                break;

            case BlockHealthToken.BlockDamageResult.HitPointsDepleted:
                this.Map.Events.Post(new BlockHitPointsDepletedEvent(local.ToGlobal(this)));
                break;

            default:
                break;
        }
        ;
        this.Map.Events.Post(new BlockDamagedEvent(this.Map, local.ToGlobal(this), work));
    }
    internal bool Contains(Vector3 global)
        => global.GetChunkCoords() == this.MapCoords;

    internal bool Contains(IntVec3 global)
        => global.X >= this.Start.X
        && global.X < this.Start.X + Size
        && global.Y >= this.Start.Y
        && global.Y < this.Start.Y + Size;

    //internal Block GetBlock(IntVec3Local local) => this.Cells[GetCellIndex(local)].Block;
    //internal Block GetBlock(CellId cellIndex) => this.Cells[cellIndex].Block;

    internal MaterialDef GetMaterial(int index)
    {
        return this.Materials[index];
    }

    internal CellSnapshot GetCellSnapshot(int cell)
    {
        return new CellSnapshot(
            this.GetBlockDef(cell),
            this.GetMaterial(cell),
            this.GetData(cell));
    }

    internal void SetMaterial(int index, MaterialDef material, bool invalidate = false)
    {
        this.Materials[index] = material;
        if (!invalidate)
            return;
        var local = GetLocalFromIndex(index);
        this.InvalidateFinal(local);
    }

    //internal void SetMaterial(int cellIndex, MaterialDef material)
    //{
    //    this.GetLocalCell(cellIndex).Material = material;
    //    var local = GetLocalFromIndex(cellIndex);
    //    this.InvalidateFinal(local);
    //}

    internal BlockDef GetBlockDef(IntVec3Local local)
    => this.BlockDefs[GetCellIndex(local)];

    internal BlockDef GetBlockDef(int cellIndex)
        => this.BlockDefs[cellIndex];

    internal Block GetBlock(IntVec3Local local)
        => this.GetBlockDef(local).Block;

    internal Block GetBlock(int cellIndex)
        => this.GetBlockDef(cellIndex).Block;
    //internal byte GetBlockData(CellId cellIndex) => this.Cells[cellIndex].BlockData;
    //internal byte GetBlockData(IntVec3Local local) => this.Cells[GetCellIndex(local)].BlockData;
    internal byte GetBlockData(IntVec3Local local) => this.GetBlockData(local.ToCellIndex());
    internal IBlockHealth GetBlockToken(IntVec3Local local) => this.BlockDamageSystem.GetBlockHealth(local);

    //internal int GetData(CellId cellIndex) => this.Cells[cellIndex].Data.Data;
    //internal MaterialDef GetMaterial(CellId cellIndex) => this.Cells[cellIndex].Material;

    //internal int GetVariation(CellId cellIndex) => this.Cells[cellIndex].Variation;
    //internal int GetVariation(IntVec3Local local) => this.Cells[GetCellIndex(local)].Variation;

    internal bool IsSolid(IntVec3Local local)
    {
        if (local.Z > this.Map.GetMaxHeight() - 1)
            return false;
        var id = GetCellIndex(local);
        return this.GetBlock(id).IsSolid(this.GetBlockData(id));
        //return this[local].IsSolid();
    }
    internal bool IsSolid(int id)
        => this.GetBlock(id).IsSolid(this.GetBlockData(id));
    
    internal Chunk LoadFromTag(SaveTag chunktag)
    {
        this.LightValid = chunktag.TagValueOrDefault<bool>("LightValid", false);
        this.EdgesValid = chunktag.TagValueOrDefault<bool>("EdgesValid", false);

        //var lightTag = chunktag["Light"].Value as List<SaveTag>;

        var serializer = new ChunkSerializer();
        serializer.Deserialize(this, chunktag);

        //var n = 0;
        //for (int h = 0; h < MapBase.MaxHeight; h++)
        //    for (int j = 0; j < Size; j++)
        //        for (int i = 0; i < Size; i++)
        //        {
        //            byte light = (byte)lightTag[n].Value;
        //            var sunlight = (byte)((light & 0xF0) >> 4);
        //            var blocklight = (byte)(light & 0x0F);
        //            //this.Light[n] = new() { Sky = sunlight, Block = blocklight };
        //            this.SkyLight[n] = sunlight;
        //            this.BlockLight[n] = blocklight;
        //            n++;
        //        }
        byte[] lightData = (byte[])chunktag["Light"].Value;
        for (int n = 0; n < Volume; n++)
        {
            byte light = lightData[n];

            this.SkyLight[n] = (byte)(light >> 4);
            this.BlockLight[n] = (byte)(light & 0x0F);
        }

        var list = chunktag.LoadListEntityRefId("Entities");
        foreach (var refId in list)
            this.Add(this.Map.World.Resolve(refId));

        this.LoadBlockEntitiesDistinct(chunktag);

        //this._RandomOrderedCells = chunktag.LoadArrayIntVec3("RandomOrderedCells");

        this.UpdateHeightMap();
        return this;
    }
    //internal void SetBlock(IntVec3Local local, Block block)
    //{
    //    this.GetLocalCell(local).Block = block;
    //    block.OnPlaced(new CellQuery(this, local));
    //    this.InvalidateFinal(local);
    //}
    //internal void SetBlock(CellId cellIndex, Block block)
    //{
    //    this.GetLocalCell(cellIndex).Block = block;
    //    var local = GetLocalFromIndex(cellIndex);
    //    this.InvalidateFinal(local);
    //}
    //internal void SetBlock(IntVec3Local local, BlockDef blockDef, bool invalidate = false)
    //{
    //    this.BlockDefs[GetCellIndex(local)] = blockDef;
    //    //blockDef.Block.OnPlaced(new CellQuery(this, local));
    //    if(invalidate)
    //        this.InvalidateFinal(local);
    //}

    internal void SetBlock(int cellIndex, BlockDef blockDef, bool invalidate = false)
    {
        this.BlockDefs[cellIndex] = blockDef;
        if (!invalidate)
            return;
        var local = GetLocalFromIndex(cellIndex);
        this.InvalidateFinal(local);
    }
    internal void SetBlockData(IntVec3Local local, byte blockData, bool invalidate = false)
    {
        this.SetBlockData(local.ToCellIndex(), blockData);
        if(invalidate)
            this.InvalidateFinal(local);

        //this.GetLocalCell(local).BlockData = blockData;
        //this.InvalidateFinal(local);
    }
  
    //internal void SetBlockData(CellId cellIndex, byte blockData)
    //{
    //    this.GetLocalCell(cellIndex).BlockData = blockData;
    //    var local = GetLocalFromIndex(cellIndex);
    //    this.InvalidateFinal(local);
    //}
    internal void SetData(CellId cellIndex, int data, bool invalidate = false)
    {
        //this.Cells[cellIndex].Data = new(data);
        this.Data[cellIndex] = data;
        if (!invalidate)
            return;
        var local = GetLocalFromIndex(cellIndex);
        this.InvalidateFinal(local);
    }
   
  

    //internal void SetVariation(CellId cellIndex, int variation)
    //{
    //    this.GetLocalCell(cellIndex).Variation = variation;
    //    var local = GetLocalFromIndex(cellIndex);
    //    this.InvalidateFinal(local);
    //}

    internal void WriteCell(int cellIndex, BlockDef block, MaterialDef material, int? variation, byte? blockdata, int? data)
    {
        if (block is not null)
            this.SetBlock(cellIndex, block);
        if (material is not null)
            this.SetMaterial(cellIndex, material);
        if (blockdata.HasValue)
            this.SetBlockData(cellIndex, blockdata.Value);
        if (variation.HasValue)
            this.SetVariation(cellIndex, variation.Value);
        if (data.HasValue)
            this.SetData(cellIndex, data.Value);
        var local = Chunk.GetLocalFromIndex(cellIndex);
        this.InvalidateCellAndLight(local);
        this.InvalidateSlice(local.Z);
        this.Map.Events.Post(new CellsInvalidatedEvent(this.Map, [local.ToGlobal(this)]));
    }

    public void Add(Entity obj)
    {
        obj.Map = this.Map;
        if (this.Entities.Contains(obj))
            throw new Exception();
        this.Entities.Add(obj);
    }

    public void Build(RenderContext ctx)
    {
        this.ValidateSlicesNew(ctx);
        this.Valid = true;
    }
    static internal Stopwatch swClassification = new();
    static internal Stopwatch swBuildSlice = new();
    static internal Stopwatch swListAllocation = new();
    static internal Stopwatch swCanvasAllocation = new();
    static internal Stopwatch swIsVisible = new();
   
    public void BuildSliceNew(Slice slice, RenderContext ctx, int z, (int x, int y) frontCells)
    {
        swBuildSlice.Start();

        var map = this.Map;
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
                var block = this.GetBlock(local);
                var global = local.ToGlobal(this);
                var isair = block == BlockDefOf.Air.Block;

                // Designations
                if (isair && map.Town.ConstructionsManager.IsDesignatedConstruction(global))
                    renderer.DrawBlock(canvas, view, BlockDefOf.Designation.Block, this, local);
                var index = Chunk.GetCellIndexInt(local);
                //var ismysterious = renderer.MysteriousBlocks && map.IsUndiscovered(global);
                var ismysterious = renderer.MysteriousBlocks && !this.GetDiscovered(index);

                // Frontmost cells
                if (global.X == frontCells.x || global.Y == frontCells.y)
                {
                    if (ismysterious)
                        renderer.DrawUnknown(frontCover, view, this, local);
                    else if (!isair)
                        renderer.DrawCell(frontCover, view, this, local);
                }
                // Regular cells
                else
                {
                    if (ismysterious)
                        renderer.DrawUnknown(topCover, view, this, local);
                    else if (!isair)
                    {
                        swIsVisible.Start();
                        bool isVisible = map.IsVisible(global);
                        swIsVisible.Stop();

                        if (!isVisible)
                            renderer.DrawCell(topCover, view, this, local);
                        else
                            renderer.DrawCell(canvas, view, this, local);
                    }
                }
            }
        swClassification.Stop();
        slice.Canvas = canvas;
        slice.Cover = topCover;
        slice.FrontCover = frontCover;
        swBuildSlice.Stop();

    }

    public void BuildSliceNewOld(Slice slice, RenderContext ctx, int z, (int x, int y) frontCells)
    {
        swBuildSlice.Start();
        var map = this.Map;
        var renderer = ctx.Renderer;
        var view = ctx.View;

        var maxCapacity = SizeSquared;

        swListAllocation.Start();
        var obstructed = new List<IntVec3Local>(maxCapacity);
        var mysterious = new List<IntVec3Local>(maxCapacity);
        var visible = new List<IntVec3Local>(maxCapacity);
        var frontmost = new List<IntVec3Local>(maxCapacity);
        var frontmostMysterious = new List<IntVec3Local>(maxCapacity);
        var designations = new List<IntVec3Local>(maxCapacity);
        swListAllocation.Stop();

        swClassification.Start();
        for (int i = 0; i < Chunk.Size; i++)
            for (int j = 0; j < Chunk.Size; j++)
            {
                var local = new IntVec3Local(i, j, z);
                var block = this.GetBlock(local);
                var global = local.ToGlobal(this);
                var isair = block == BlockDefOf.Air.Block;
               
                if (isair && this.Map.Town.ConstructionsManager.IsDesignatedConstruction(global))
                    designations.Add(local);
               
                var ismysterious = renderer.MysteriousBlocks && map.IsUndiscovered(global);

                if (global.X == frontCells.x || global.Y == frontCells.y)
                {
                    if (ismysterious)
                        frontmostMysterious.Add(local);
                    else if (!isair)
                        frontmost.Add(local);
                }
                else
                {
                    if (ismysterious)
                        mysterious.Add(local);
                    else
                    {
                        if (!isair)
                        {
                            if (!map.IsVisible(global))
                                obstructed.Add(local);
                            else
                                visible.Add(local);
                        }
                    }
                }
            }
        swClassification.Stop();
        swCanvasAllocation.Start();
        var canvas = new Canvas(Game1.Instance.GraphicsDevice, visible.Count + designations.Count);
        var topCover = new Canvas(Game1.Instance.GraphicsDevice, obstructed.Count + mysterious.Count);
        var frontCover = new Canvas(Game1.Instance.GraphicsDevice, frontmost.Count + frontmostMysterious.Count);
        swCanvasAllocation.Stop();
        foreach (var cell in designations)
            renderer.DrawBlock(canvas, view, BlockDefOf.Designation.Block, this, cell);
        foreach (var cell in obstructed)
            renderer.DrawCell(topCover, view, this, cell);

        foreach (var cell in mysterious)
            renderer.DrawUnknown(topCover, view, this, cell);//);

        foreach (var cell in visible)
            renderer.DrawCell(canvas, view, this, cell);

        foreach (var cell in frontmost)
            renderer.DrawCell(frontCover, view, this, cell);

        foreach (var cell in frontmostMysterious)
            renderer.DrawUnknown(frontCover, view, this, cell);

        slice.Canvas = canvas;
        slice.Cover = topCover;
        slice.FrontCover = frontCover;
        swBuildSlice.Stop();
    }
    //public void BuildSliceNew(Slice slice, RenderContext ctx, int z, (int x, int y) frontCells)
    //{
    //    var map = this.Map;
    //    var renderer = ctx.Renderer;
    //    var view = ctx.View;

    //    var maxCapacity = Size * Size;
    //    var obstructed = new List<IntVec3Local>(maxCapacity);
    //    var mysterious = new List<IntVec3Local>(maxCapacity);
    //    var visible = new List<IntVec3Local>(maxCapacity);
    //    var frontmost = new List<IntVec3Local>(maxCapacity);
    //    var frontmostMysterious = new List<IntVec3Local>(maxCapacity);

    //    var canvas = new Canvas(Game1.Instance.GraphicsDevice, visible.Count + frontmost.Count + frontmostMysterious.Count);

    //    for (int i = 0; i < Chunk.Size; i++)
    //        for (int j = 0; j < Chunk.Size; j++)
    //        {
    //            var local = new IntVec3(i, j, z);
    //            var block = this.GetBlock(local);
    //            var global = local.ToGlobal(this);
    //            var isair = block == BlockDefOf.Air.Block;// BlockDefOf.Air;
    //            // HACK
    //            if (isair && this.Map.Town.ConstructionsManager.IsDesignatedConstruction(global))
    //                //if (isair && this.Map.Town.DesignationManager.IsDesignation(global, DesignationDefOf.Construct)) // HACK
    //                renderer.DrawBlock(canvas, view, BlockDefOf.Designation.Block, this, global);

    //            var isobstructed = !map.IsVisible(global);// || !(global.X == frontCellX || global.Y == frontCellY);
    //            var isundiscovered = map.IsUndiscovered(global);
    //            var ismysterious = renderer.MysteriousBlocks && isundiscovered;

    //            if (global.X == frontCells.x || global.Y == frontCells.y)
    //            {
    //                //if (ismysterious)
    //                //    frontmostMysterious.Add(local);
    //                //if (!isair)
    //                //    frontmost.Add(local);
    //                if (ismysterious)
    //                    frontmostMysterious.Add(local);
    //                else if (!isair)
    //                    frontmost.Add(local);
    //            }
    //            else
    //            {
    //                if (ismysterious)
    //                    mysterious.Add(local);
    //                else
    //                {
    //                    if (!isair)
    //                    {
    //                        if (isobstructed)
    //                            obstructed.Add(local);
    //                        else
    //                            visible.Add(local);
    //                    }
    //                }
    //            }
    //        }

    //    var topCover = new Canvas(Game1.Instance.GraphicsDevice, obstructed.Count + mysterious.Count);
    //    var frontCover = new Canvas(Game1.Instance.GraphicsDevice, frontmost.Count + frontmostMysterious.Count);

    //    foreach (var cell in obstructed)
    //        renderer.DrawCell(topCover, view, this, cell);//, cell.LocalCoords.ToGlobal(this));

    //    foreach (var cell in mysterious)
    //        renderer.DrawUnknown(topCover, view, this, cell);//);

    //    foreach (var cell in visible)
    //        renderer.DrawCell(canvas, view, this, cell);//, cell.LocalCoords.ToGlobal(this));

    //    //foreach (var cell in frontmost)
    //    //    renderer.DrawCell(canvas, view, this, cell);//, cell.LocalCoords.ToGlobal(this));

    //    //foreach (var cell in frontmostMysterious)
    //    //    renderer.DrawUnknown(canvas, view, this, cell);

    //    foreach (var cell in frontmost)
    //        renderer.DrawCell(frontCover, view, this, cell);

    //    foreach (var cell in frontmostMysterious)
    //        renderer.DrawUnknown(frontCover, view, this, cell);

    //    slice.Canvas = canvas;
    //    slice.Cover = topCover;
    //    slice.FrontCover = frontCover;
    //}
    public void CacheLight(int cellId, LightToken token)
    {
        this.LightCache[cellId] = token;
    }
    //public void CacheLight(IntVec3Local local, LightToken token)
    //{
    //    this.LightCache[local] = token;
    //}

    public Chunk Clone()
    {
        Chunk chunk;
        var w = new DataWriter();
        this.Write(w);
        w.BaseStream.Position = 0;
        using DataReader r = new(w.BaseStream);
        chunk = Chunk.Create(r);
        chunk.Map = this.Map;
        return chunk;
    }
    //public static Chunk Create(MapBase map, Vector2 pos)
    //{
    //    Chunk chunk = new(pos);
    //    chunk.Map = map;
    //    return chunk;
    //}
    //public static Chunk Create(MapBase map, int x, int y)
    //{
    //    Chunk chunk = new(new Vector2(x, y));
    //    chunk.Map = map;
    //    return chunk;
    //}
    public static Chunk Create(MapBase map, Vector2 pos)
    {
        return new Chunk(map, pos);
    }

    public static Chunk Create(MapBase map, int x, int y)
    {
        return new Chunk(map, new Vector2(x, y));
    }

    public void DrawInterface(SpriteBatch sb, MapView viewport)
    {
        foreach (var obj in this.Entities)
            obj.DrawInterface(sb, viewport);
        foreach (var blockentity in this.BlockEntitiesByOrigin)
            blockentity.Value.DrawUI(sb, viewport, blockentity.Key.ToGlobal(this));
        this.DrawBlockTokens(sb, viewport);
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

        //foreach (var blockentity in this.BlockEntitiesByPosition)
        //    blockentity.Value.Draw(renderer, view.Camera, blockentity.Key.ToGlobal(this));
    }
    public void DrawTransparentLayers(Renderer renderer, MapView view, Effect effect)
    {
        //Coords.Iso(camera, this.MapCoords.X * Chunk.Size, this.MapCoords.Y * Chunk.Size, 0, out float x, out float y);
        //Coords.Rotate(camera, this.MapCoords.X, this.MapCoords.Y, out int rotx, out int roty);
        view.Iso(this.MapCoords.X * Chunk.Size, this.MapCoords.Y * Chunk.Size, 0, out float x, out float y);
        view.Rotate(this.MapCoords.X, this.MapCoords.Y, out int rotx, out int roty);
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

    //public IEnumerable<(IntVec3Local local, BlockEntity entity)> GetBlockEntitiesByPosition()
    //{
    //    foreach (var be in this.BlockEntitiesByOrigin)
    //        yield return (be.Key, be.Value);
    //}
    public IEnumerable<(IntVec3Local local, BlockEntity entity)> GetBlockEntitiesByPosition()
    {
        foreach (var be in this.BlockEntitiesByPosition)
        {
            if (this.TryGetBlockEntity(be.Key, out var entity))
                yield return (be.Key, entity);
        }
    }
    public byte GetBlockLight(IntVec3Local local)
    => this.GetBlockLight(local.X, local.Y, local.Z);

    public byte GetBlockLight(int cellIndex)
        => this.BlockLight[cellIndex];

    public byte GetBlockLight(int x, int y, int z)
        => this.BlockLight[GetCellIndex(x, y, z)];

    public byte GetSkylight(IntVec3Local local)
        => this.GetSkylight(local.X, local.Y, local.Z);

    public byte GetSkylight(int cellIndex)
        => this.SkyLight[cellIndex];

    public byte GetSkylight(int x, int y, int z)
    {
        if (z >= this.Map.GetMaxHeight())
            return 15;

        return this.SkyLight[GetCellIndex(x, y, z)];
    }

    private static int GetHeightMapIndex(int x, int y)
       => (y << 4) | x;

    internal int GetHeightMap(int x, int y)
        => this.HeightMap[GetHeightMapIndex(x, y)];

    private void SetHeightMap(int x, int y, int value)
        => this.HeightMap[GetHeightMapIndex(x, y)] = value;

    public static CellId GetCellIndex(IntVec3 global)
        => GetCellIndex(global.X, global.Y, global.Z);
    public static int GetCellIndexInt(IntVec3 global)
        => GetCellIndex(global.X, global.Y, global.Z);

    public static int GetCellIndex(IntVec3Local local)
        => GetCellIndex(local.X, local.Y, local.Z);

    public static int GetCellIndex(int x, int y, int z)
        => (z << 8) | ((y & 15) << 4) | (x & 15);

    internal const int CellIndexVerticalOffsetUnit = 1 << 8;

    public static IntVec3Local GetLocalFromIndex(int index)
        => new(index % Size, (index / Size) % Size, index / (SizeSquared));

    public IntVec3 GetRandomCellInOrder(int index)
    {
        if (index >= Volume)
            throw new Exception();
        return this.RandomOrderedCells[index];
    }

    public float GetSkylightPercentage(int index)
        => this.GetSkylight(index) / 15f;

    public void Invalidate()
    {
        foreach (var slice in this.Slices)
            slice?.Valid = false;
        this.Valid = false;
    }

    //public void InvalidateCell(IntVec3Local cell)
    //{
    //    this.BlockDamageSystem.Delete(cell);
    //    var pos = this.QueryPosition(cell);
    //    this.InvalidateLight(pos.Global);
    //    this.CellsToValidate.Add(pos);
    //}

    public void InvalidateCell(IntVec3Local cell)
    {
        this.BlockDamageSystem.Delete(cell);
        this.CellsToValidate.Add(this.QueryPosition(cell));
    }

    public void InvalidateCellWithoutLight(IntVec3Local cell)
    {
        this.BlockDamageSystem.Delete(cell);
        this.CellsToValidate.Add(this.QueryPosition(cell));
    }

    public void InvalidateCellAndLight(IntVec3Local cell)
    {
        this.InvalidateCell(cell);
        this.InvalidateLight(this.QueryPosition(cell).Global);
    }

    public void InvalidateEdges()
    {
        this.EdgesValid = false;
    }

    public void InvalidateHeightmap(int localx, int localy)
    {
        // invalidate heightmap immediately?
        // TODO: invalidate coordinates and update heightmap at the next tick, so as to prevent updating the same column multiple times in case of multiple block changes
        //this.UpdateHeightMapColumn(localx, localy);
        this.UpdateHeightMapColumnWithLightSmart(localx, localy);
    }

    public void InvalidateLight(IntVec3 global)
    {
        var z = global.Z;
        //foreach (var n in global.GetAdjacentLazy())
        for(int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
        {
            var n = global + IntVec3.AdjacentIntVec3[i];
            if (this.Contains(n))
            {
                this.InvalidateLightCache(n);
                this.InvalidateSlice(z);
            }
            else
            {
                if (this.Map.GetChunk(n) is Chunk nchunk)
                {
                    nchunk.InvalidateLightCache(n);
                    nchunk.InvalidateSlice(z);
                }
            }
        }
        // invalidate top and bottom cells
        if (this.Slices.Length != 0)
        {
            if (z > 0)
                this.InvalidateSlice(z - 1);
            if (z < this.Map.GetMaxHeight() - 1)
                this.InvalidateSlice(z + 1);
        }
    }

    public void InvalidateMesh()
    {
        this.Valid = false;
    }

    public void InvalidateSlice(byte z)
    {
        this.Slices[z].Valid = false;
        this.InvalidateMesh();
    }

    public void InvalidateSlice(int z)
        => this.InvalidateSlice((byte)z);

    public bool IsAboveHeightMap(int x, int y, int z)
        => z > this.GetHeightMap(x, y);
          //=> z > this.HeightMap[(y << 4) | x];
          //=> z > this.HeightMap[x][y];

    public bool IsAboveHeightMap(IntVec3Local local)
        => this.IsAboveHeightMap(local.X, local.Y, local.Z);

    //public bool IsAboveHeightMap(CellId cellIndex)
    //{
    //    int columnIndex = cellIndex & 0xFF;
    //    int z = cellIndex >> 8;
    //    return z > this.HeightMap[columnIndex];
    //}

    //public bool IsAboveHeightMap(CellId cellIndex)
    //{
    //    int columnIndex = cellIndex & 0xFF;
    //    int z = cellIndex >> 8;

    //    return z > this.HeightMap[columnIndex];
    //}

    //public bool IsAboveHeightMap(IntVec3Local local)
    //    => local.Z > this.HeightMap[local.X][local.Y];

    //public bool IsAboveHeightMap(int localx, int localy, int localz)
    //    => localz > this.HeightMap[localx][localy];

    public static Chunk Load(MapBase map, Vector2 key, SaveTag tag)
    {
        return new Chunk(map, key).LoadFromTag(tag);
    }

    public void OnCameraRotated()
    {
        this.LightCache.Clear();
    }

    public CellQuery Query(IntVec3Local local)
        => new(this, local);

    public bool Remove(Entity obj)
    {
        if (!this.Entities.Remove(obj))
            throw new Exception();
        return true;
    }

    public SaveTag SaveToTag()
    {
        $"saving chunk {this.MapCoords}".ToConsole();

        var chunktag = new SaveTag(SaveTag.Types.Compound, "Chunk");

        var heightTag = new SaveTag(SaveTag.Types.List, "Heightmap", SaveTag.Types.Byte);
        //var visibleCells = new SaveTag(SaveTag.Types.List, "VisibleCells", SaveTag.Types.Int);


        var sw = Stopwatch.StartNew();

        var serializer = new ChunkSerializer();
        serializer.Serialize(this, chunktag);

        sw.Stop();
        $"cells saved in {sw.ElapsedMilliseconds} ms".ToConsole();

        sw.Restart();
        //var lightTag = new SaveTag(SaveTag.Types.List, "Light", SaveTag.Types.Byte); 
        //int n = 0;
        //for (int n = 0; n < Volume; n++)
        //{
        //    byte light = (byte)((this.SkyLight[n] << 4) + this.BlockLight[n]);
        //    lightTag.Add(new SaveTag(SaveTag.Types.Byte, "", light));
        //}

        byte[] lightData = new byte[Volume];

        for (int n = 0; n < Volume; n++)
        {
            lightData[n] = (byte)((this.SkyLight[n] << 4) | this.BlockLight[n]);
        }

        chunktag.Add(new SaveTag(
            SaveTag.Types.ByteArray,
            "Light",
            lightData));

        sw.Stop();
        $"light saved in {sw.ElapsedMilliseconds} ms".ToConsole();

        //sw.Restart();
        //for (int j = 0; j < Size; j++)
        //    for (int i = 0; i < Size; i++)
        //        heightTag.Add(new SaveTag(SaveTag.Types.Byte, "", (byte)this.HeightMap[i][j]));

        //sw.Stop();
        //string.Format("heightmap saved in {0} ms", sw.ElapsedMilliseconds).ToConsole();

        var entityRefIds = this.Entities.Select(e => e.RefId).ToList();
        //var entitiestag = entityRefIds.Save("Entities");

        var blockEntitiesTag = this.SaveBlockEntitiesDistinct();

        chunktag.Add(new SaveTag(SaveTag.Types.Bool, "LightValid", this.LightValid));
        chunktag.Add(new SaveTag(SaveTag.Types.Bool, "EdgesValid", this.EdgesValid));
        //chunktag.Add(lightTag);
        chunktag.Add(heightTag);
        //chunktag.Add(visibleCells);
        //chunktag.Add(entitiestag);
        chunktag.Save("Entities", entityRefIds);
        chunktag.Add(blockEntitiesTag);
        //chunktag.Add(this.RandomOrderedCells.Save("RandomOrderedCells"));
        $"saved chunk {this.MapCoords}".ToConsole();
        return chunktag;
    }

    //public void SetBlockEntity(BlockEntity entity, IntVec3 local)
    //{
    //    entity.Map = this.Map;
    //    this.BlockEntitiesByPosition[local] = entity;
    //}
    public void SetBlockEntity(BlockEntity entity, IntVec3 local)
    {
        entity.Map = this.Map;

        var origin = entity.Cell;
        this.BlockEntitiesByPosition[local] = origin;

        if (this.Contains(origin))
            this.BlockEntitiesByOrigin[origin] = entity;

        this.InvalidateSlice(local.Z);
    }
    public void SetBlockLight(IntVec3Local local, byte value)
    {
        var index = GetCellIndex(local);
        this.BlockLight[index] = value;
        var global = local.ToGlobal(this);
        this.InvalidateLight(global);
    }
    public void SetBlockLight(CellId index, byte value)
    {
        this.BlockLight[index] = value;
        var global = Chunk.GetLocalFromIndex(index).ToGlobal(this);
        this.InvalidateLight(global);
    }
    public void SetBlockLight(PositionQuery pos, byte value)
    {
        this.BlockLight[pos.CellIndex] = value;
        this.InvalidateLight(pos.Global);
    }

    public void SetSkylight(IntVec3Local local, byte value)
        => this.SetSkylight(local.X, local.Y, local.Z, value);

    public void SetSkylight(CellId index, IntVec3 global, byte value)
    {
        this.SkyLight[index] = value;
        this.InvalidateLight(global);
    }
    public void SetSkylight(PositionQuery pos, byte value)
    {
        this.SkyLight[pos.CellIndex] = value;
        //var light = this.GetSkylight(pos.Global);
        this.InvalidateLight(pos.Global);
    }
    public void SetSkylight(CellId index, byte value)
    {
        this.SkyLight[index] = value;
        this.InvalidateLight(Chunk.GetLocalFromIndex(index).ToGlobal(this));
    }

    public void SetSkylight(int x, int y, int z, byte value)
    {
        this.SkyLight[GetCellIndex(x, y, z)] = value;
        var global = new IntVec3(this.Start.X + x, this.Start.Y + y, z);
        this.InvalidateLight(global);
    }
    public void SetSkylightRaw(int index, byte value)
    {
        this.SkyLight[index] = value;
    }
    public override string ToString()
    {
        string text =
            "Local: " + this.MapCoords.ToString() +
              "\nGlobal: " + this.Start.ToString() +
               "\nObjects: " + this.Entities.Count +
            "\nCells to validate: " + this.CellsToValidate.Count;

        text += "Objects: " + this.Entities.Count.ToString() + "\n";
        return text.Remove(text.Length - 1);
    }

    //public bool TryGetBlockEntity(IntVec3 local, out BlockEntity entity)
    //{
    //    return this.BlockEntitiesByOrigin.TryGetValue(local, out entity);
    //}
    public bool TryGetBlockEntity(IntVec3 local, out BlockEntity entity)
    {
        entity = null;

        if (!this.BlockEntitiesByPosition.TryGetValue(local, out var origin))
            return false;

        if (!this.Map.TryGetChunk(origin, out var ownerChunk))
            return false;

        return ownerChunk.BlockEntitiesByOrigin.TryGetValue(origin, out entity);
    }
    public bool TryGetCachedLight(int cellId, out LightToken token)
    {
        return this.LightCache.TryGetValue(cellId, out token);
    }
    public static bool TryGetFinalLight(MapBase map, IntVec3 global, out byte sky, out byte block)
        => TryGetFinalLight(map, global.X, global.Y, global.Z, out sky, out block);

    public static bool TryGetFinalLight(MapBase map, int globalX, int globalY, int globalZ, out byte sky, out byte block)
    {
        sky = 0;
        block = 0;
        if (globalZ > MapBase.MaxHeight - 1)
            return false;
        if (globalZ < 0)
            return false;

        var global = new IntVec3(globalX, globalY, globalZ);
        if (!map.TryGetChunk(global, out Chunk chunk))
        {
            // return full skylight if adjacent neighbor chunk doesn't exist?
            sky = 15;
            return false;
        }
        int lx = globalX - chunk.X * Chunk.Size;
        int ly = globalY - chunk.Y * Chunk.Size;
        //byte finalsun = (byte)Math.Max(0, chunk.GetSkylight(lx, ly, globalZ) - map.GetSkyDarkness());
        byte finalsun = (byte)Math.Max((byte)0, chunk.GetSkylight(lx, ly, globalZ));// - map.GetSkyDarkness());
        sky = finalsun;
        block = chunk.GetBlockLight(lx, ly, globalZ);
        return true;
    }

    public static bool TryGetSunlight(MapBase map, IntVec3 global, out byte sunlight)
    {
        sunlight = 0;

        if (global.Z > map.GetMaxHeight() - 1)
            return false;
        if (global.Z < 0)
            return false;

        if (!map.TryGetChunk(global, out var chunk))
            return false;

        int x = global.X - chunk.Start.X;
        int y = global.Y - chunk.Start.Y;
        sunlight = chunk.GetSkylight(x, y, global.Z);
        return true;
    }
    //public bool TryRemoveBlockEntity(IntVec3 local, out BlockEntity entity)
    //{
    //    if (this.BlockEntitiesByOrigin.TryGetValue(local, out entity))
    //    {
    //        foreach (var cell in entity.CellsOccupied)
    //            this.BlockEntitiesByOrigin.Remove(cell.ToLocal());
    //    }
    //    return entity is not null;
    //}
    public bool TryRemoveBlockEntity(IntVec3 local, out BlockEntity entity)
    {
        entity = null;

        if (!this.BlockEntitiesByPosition.TryGetValue(local, out var origin))
            return false;

        if (!this.Map.TryGetChunk(origin, out var ownerChunk))
            return false;

        if (!ownerChunk.BlockEntitiesByOrigin.TryGetValue(origin, out entity))
            return false;

        this.BlockEntitiesByPosition.Remove(local);

        if (local.ToGlobal(this) == origin)
            ownerChunk.BlockEntitiesByOrigin.Remove(origin);

        return true;
    }
    public void UpdateHeightMap()
    {
        for (int j = 0; j < Size; j++)
            for (int i = 0; i < Size; i++)
                this.UpdateHeightMapColumn(i, j, false);
    }

    public void UpdateHeightMapColumn(int localx, int localy, bool invalidate = true)
    {
        int z;
        byte light;
        //Cell cell;
        light = 15;
        z = MapBase.MaxHeight - 1;
        bool hit = false;
        while (z >= 0)
        {
            var cellIndex = GetCellIndex(localx, localy, z);
            //cell = this.GetLocalCell(localx, localy, z);
            var blockdef = this.GetBlockDef(cellIndex);
            if (!hit)
                if (blockdef != BlockDefOf.Air)
                {
                    hit = true;
                }
            //if (cell.Opaque)
            if(blockdef.Block.IsOpaque(this.GetBlockData(cellIndex)))
            {
                if (light > 0)
                {
                    //this.HeightMap[localx][localy] = z;
                    this.SetHeightMap(localx, localy, z);
                    light = 0;
                }
            }
            //this.SetSkylight(localx, localy, z, light);
            if (invalidate)
                this.InvalidateCellAndLight(new IntVec3(localx, localy, z));
            z--;
        }

        if (light > 0)
            //this.HeightMap[localx][localy] = z;
            this.SetHeightMap(localx, localy, z);
    }

    /// <summary>
    /// the current ont
    /// </summary>
    /// <param name="localx"></param>
    /// <param name="localy"></param>
    public void UpdateHeightMapColumnWithLightSmart(int localx, int localy)
    {
        int z;
        z = MapBase.MaxHeight - 1;
        bool found = false;
        bool hit = false;
        var oldValue = this.GetHeightMap(localx, localy);
        int minVal = 0, maxVal = this.Map.GetMaxHeight();
        //List<PositionQuery> positionsForLightUpdate = new();
        while (z >= 0)
        {
            var index = Chunk.GetCellIndex(localx, localy, z);
            if (!hit)
            {
                var block = this.GetBlockDef(index);
                if (block != BlockDefOf.Air)
                {
                    hit = true;
                }
            }
            var opaque = this.IsOpaque(index);
            if (opaque)
            {
                if (!found)
                {
                    found = true;
                    int newValue = z;
                    this.SetHeightMap(localx, localy, newValue);
                    if (newValue > oldValue)
                    {
                        minVal = oldValue;
                        maxVal = newValue;
                    }
                    else if (newValue < oldValue)
                    {
                        minVal = newValue;
                        maxVal = oldValue;
                    }
                    else return; // new heightmap value is same as previous one so return
                }
            }

            if (found && (minVal <= z && z <= maxVal)) // if a new heightmap value found, invalidate cells inbetween the old and the new one
            {
                this.InvalidateCellAndLight(new IntVec3Local(localx, localy, z)); // why did i have this commented out? it caused slice meshes not getting updated light
                //positionsForLightUpdate.Add(this.QueryPosition(new IntVec3Local(localx, localy, z)));
            }
            // todo need to call lighting engine for all cells that have been darkened
            z--;
        }
        //this.Map.LightingEngine.HandleImmediate(positionsForLightUpdate);
        if (!found)
            this.SetHeightMap(localx, localy, 0);
    }

    public void ValidateCells()
    {
        if (this.CellsToValidate.Count > 0)
            this.Map.LightingEngine.HandleImmediate(this.CellsToValidate);
        foreach (var pos in this.CellsToValidate)
        {
            this.InvalidateSlice(pos.Local.Z);
            this.InvalidateMesh();
        }
        this.CellsToValidate.Clear();
    }

    public void ValidateSlicesNew(RenderContext ctx)
    {
        if (ctx.Map != this.Map)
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

    //public IEnumerable<BlockEntity> BlockEntities => this.BlockEntitiesByOrigin.Values.Distinct();
    public IEnumerable<BlockEntity> BlockEntities =>
        this.BlockEntitiesByOrigin.Values;

    static public IEnumerable<IntVec2> Columns
    {
        get
        {
            for (int i = 0; i < Size; i++)
                for (int j = 0; j < Size; j++)
                    yield return new IntVec2(i, j);
        }
    }

    public string DirectoryName => (this.MapCoords.X.ToString() + "." + this.MapCoords.Y.ToString()) + "/";

    public string FullDirPath => this.Map.GetFullPath() + "/chunks/" + this.DirectoryName;

    public WorldBase World => this.Map.World;

    public class Slice
    {
        public Canvas Canvas;
        public Canvas Cover;
        public Canvas FrontCover;
        public MySpriteBatch Unknown;
        public bool Valid;
    }

    #region Initialization
    public double GetGradientAt(int localx, int localy, int localz)
    {
        throw new NotImplementedException();
    }

    public Chunk InitCells()
    {
        Array.Fill(this.BlockDefs, BlockDefOf.Air);
        return this;
    }
    #endregion


    #region Public Properties
    public IntVec2 MapCoords
    {
        get => new(this.X, this.Y);
        set
        {
            this.X = value.X;
            this.Y = value.Y;
            this.Start = this.MapCoords * Size;
        }
    }
    internal void ResolveReferences()
    {
        foreach (var c in this.Controllers)
            c.ResolveReferences();
    }

    public static readonly int Width = Block.Width * Size;
    public static readonly int Height = MapBase.MaxHeight * Block.BlockHeight + Size * Block.Depth;
    public static readonly Rectangle Bounds = new(-Width / 2, -Height / 2, Width, Height);

    public Rectangle GetScreenBounds(MapView viewport)
    {
        Rectangle chunkBounds = viewport.GetScreenBounds(this.Start.X + Chunk.Size / 2, this.Start.Y + Chunk.Size / 2, MapBase.MaxHeight / 2, Bounds);  //chunk.Value.GetBounds(camera);
        return chunkBounds;
    }
    #endregion


    #region Updating
    public void Validate()
    {
        this.ValidateHeightmap();
        this.ValidateCells();
    }

    public void HitTestEntities(MapView viewport)
    {
        foreach (var o in this.Entities)
            o.HitTest(viewport);
    }

    private void ValidateHeightmap()
    {
        foreach (var pos in this.DirtyHeightmapColumns)
            this.UpdateHeightMapColumnWithLightSmart(pos.X, pos.Y);
        this.DirtyHeightmapColumns.Clear();
    }
    public static int FlushedColumnsCount;
    public void FlushDirtyHeightmapColumns()
    {
        if (this.DirtyHeightmapColumns.Count == 0)
            return;
        FlushedColumnsCount = this.DirtyHeightmapColumns.Count;
        foreach (var pos in this.DirtyHeightmapColumns)
            this.UpdateHeightMapColumn(pos.X, pos.Y, false);

        this.DirtyHeightmapColumns.Clear();
        $"chunk:{this.MapCoords} flushed {FlushedColumnsCount} dirty heightmap columns".ToConsole();
    }
    public void InvalidateHeightmapIfTopmost(int x, int y, int z)
    {
        if (this.GetHeightMap(x, y) == z)
            this.MarkHeightmapDirty(x, y);
    }
    public void MarkHeightmapDirty(int localx, int localy)
    {
        this.DirtyHeightmapColumns.Add(new IntVec2(localx, localy));
    }

    public void Tick()
    {
        this.TickEntities();
        this.TickBlockEntities();
        this.TickBlockTokens();
        this.TickControllers();
    }

    void TickControllers()
    {
        foreach (var c in this.Controllers)
            c.Tick();
    }

    void TickBlockTokens()
        => this.BlockDamageSystem.Tick();

    //private void TickBlockEntities()
    //{
    //    foreach (var blockentity in this.BlockEntitiesByOrigin.ToList())
    //        blockentity.Value.Tick(this.Map, blockentity.Key.ToGlobal(this));
    //}
    private void TickBlockEntities()
    {
        foreach (var blockentity in this.BlockEntitiesByOrigin.Values.ToList())
            blockentity.Tick(this.Map, blockentity.Cell);
    }
    private void TickEntities()
    {
        var objectList = this.Entities.ToArray();
        var objCount = objectList.Length;
        for (int i = 0; i < objCount; i++)
        {
            var obj = objectList[i];
            if (obj.IsSpawned) // BECAUSE obj might have been despawned or disposed as a result of a previous object's tick, for example an item stack absorbing another item stack in the physicscomponent
                obj.Tick(); // make an item stack merge itself to the other stack instead of the other way around? so that i don't have to do this check
        }
    }
    #endregion

    #region Saving and Loading
    public string GetDirectoryPath()
    {
        return this.Map.GetFullPath() + "/chunks/" + this.DirectoryName;
    }

    internal void SaveToFile()
    {
        Chunk copy = this.Clone();
        string filename = GetFilename(this.MapCoords);
        string newFile = "_" + filename;

        string directory = this.GetDirectoryPath();
        directory = @"/Saves/Worlds/" + this.Map.World.Name + "/" + this.Map.GetFolderName() + "/chunks/";

        string working = Directory.GetCurrentDirectory();
        string fullpath = this.Map.GetFullPath() + "/chunks/" + this.DirectoryName;

        if (!Directory.Exists(fullpath))
            Directory.CreateDirectory(fullpath);
        copy.SaveToFile(newFile);
        if (File.Exists(fullpath + filename))
            try
            {
                File.Replace(fullpath + newFile, fullpath + filename, fullpath + filename + ".bak");
                File.Delete(fullpath + filename + ".bak");
            }
            catch (IOException)
            {
                Server.Instance.ConsoleBox.Write(Color.Red, "SERVER", "Error saving Chunk " + copy.MapCoords.ToString());
                // recover back up here?
            }
        else
            File.Move(fullpath + newFile, fullpath + filename);

        Server.Instance.ConsoleBox.Write(Color.Lime, "SERVER", "Chunk " + copy.MapCoords.ToString() + " saved succesfully \"" + directory + filename + "\"");
    }
    internal string SaveToFile(string filename)
    {
        string directory = this.FullDirPath;
        DateTime now = DateTime.Now;
        SaveTag chunktag;
        using (var stream = new MemoryStream())
        {
            var writer = new BinaryWriter(stream);
            chunktag = this.SaveToTag();
            chunktag.WriteTo(writer);
            Compress(stream, directory + filename);
            stream.Close();
        }
        Console.WriteLine(filename + " saved in " + (DateTime.Now - now).ToString());
        return directory + GetFilename(this.MapCoords);
    }

    //private Dictionary<BlockEntity, List<IntVec3>> GetDistinctBlockEntities()
    //{
    //    var distinct = new Dictionary<BlockEntity, List<IntVec3>>();
    //    foreach (var ent in this.BlockEntitiesByOrigin)
    //    {
    //        if (!distinct.TryGetValue(ent.Value, out var existing))
    //        {
    //            existing = new List<IntVec3>();
    //            distinct.Add(ent.Value, existing);
    //        }
    //        existing.Add(ent.Key);
    //    }
    //    return distinct;
    //}
    private Dictionary<IntVec3, List<IntVec3>> GetDistinctBlockEntities()
    {
        var distinct = new Dictionary<IntVec3, List<IntVec3>>();

        foreach (var (local, origin) in this.BlockEntitiesByPosition)
        {
            if (!distinct.TryGetValue(origin, out var positions))
            {
                positions = [];
                distinct.Add(origin, positions);
            }

            positions.Add(local);
        }

        return distinct;
    }

    public static Chunk Load(MapBase map, string fullpath)
    {
        string filename = fullpath.Split('\\').Last();
        string[] c = filename.Split('.');
        var coords = new Vector2(Convert.ToInt32(c[0]), Convert.ToInt32(c[1]));
        var chunk = new Chunk(coords)
        {
            Map = map
        };
        using (FileStream stream = new FileStream(fullpath, FileMode.Open))
        {
            var buffer = DecompressAll(stream);
            using MemoryStream decompressedStream = new(buffer);
            using BinaryReader reader = new(decompressedStream);
            SaveTag chunktag = SaveTag.Read(reader);
            chunk.LoadFromTag(chunktag);
            reader.Close();
        }
        return chunk;
    }
    private SaveTag SaveBlockEntitiesDistinct()
    {
        var blockEntitiesTag = new SaveTag(SaveTag.Types.List, "BlockEntities", SaveTag.Types.Compound);
        var distinct = this.GetDistinctBlockEntities();

        foreach (var ent in distinct)
        {
            var tag = new SaveTag(SaveTag.Types.Compound, "");
            var origin = ent.Key;

            origin.Save(tag, "OriginGlobal");

            if (this.Contains(origin))
            {
                if (this.BlockEntitiesByOrigin.TryGetValue(origin, out var entity))
                {
                    var entitySaveTag = entity.Save("Entity");
                    if (entitySaveTag is not null)
                        tag.Add(entitySaveTag);
                }
            }
            else
            {
                tag.Add(ent.Value.Save("PositionsLocal"));
            }

            blockEntitiesTag.Add(tag);
        }

        return blockEntitiesTag;
    }
    //private SaveTag SaveBlockEntitiesDistinct()
    //{
    //    var blockEntitiesTag = new SaveTag(SaveTag.Types.List, "BlockEntities", SaveTag.Types.Compound);
    //    var distinct = this.GetDistinctBlockEntities();
    //    foreach (var ent in distinct)
    //    {
    //        var tag = new SaveTag(SaveTag.Types.Compound, "");
    //        var origin = ent.Key.OriginGlobal;
    //        origin.Save(tag, "OriginGlobal");

    //        if (this.Contains(origin)) // ONLY SAVE BLOCKENTITY IF THE ORIGIN IS IN THIS CHUNK
    //        {
    //            var entitysavetag = ent.Key.Save("Entity");
    //            if (entitysavetag is not null)
    //                tag.Add(entitysavetag);
    //        }
    //        else
    //            tag.Add(ent.Value.Save("PositionsLocal")); // all local positions where the entity is occupying (NOT INCLUDING POSITIONS IN NEIGHBORING CHUNKS)
    //        blockEntitiesTag.Add(tag); // the block entity is saved ONCE in the chunk the origin is contained, and all occupied cells are saved with it (global positions)
    //                                   // secondary blockentity positions save only the global origin position and retrieve the blockentity on chunk load,
    //                                   // or if the origin chunk hasn't loaded yet, when it loads it registers the blockentity using the saved occupiedcells in the blockentity class
    //    }
    //    return blockEntitiesTag;
    //}
    private void LoadBlockEntitiesDistinct(SaveTag chunktag)
    {
        if (chunktag.TryGetTag("BlockEntities", out var blockEntitiesTag))
        {
            foreach (SaveTag tag in blockEntitiesTag.Value as List<SaveTag>)
            {
                var origin = tag.LoadIntVec3("OriginGlobal");

                if (this.Contains(origin))
                {
                    var entity = BlockEntity.Create(tag["Entity"]);
                    entity.Map = this.Map;

                    this.BlockEntitiesByOrigin[origin] = entity;

                    foreach (var global in entity.CellsOccupied)
                    {
                        if (this.Contains(global))
                            this.BlockEntitiesByPosition[global.ToLocal()] = origin;
                    }
                }
                else
                {
                    var positions = tag["PositionsLocal"].LoadListVector3();

                    foreach (var local in positions)
                        this.BlockEntitiesByPosition[local] = origin;
                }
            }
        }
    }
    //private void LoadBlockEntitiesDistinct(SaveTag chunktag)
    //{
    //    if (chunktag.TryGetTag("BlockEntities", out var blentitiesjTag))
    //        foreach (SaveTag tag in blentitiesjTag.Value as List<SaveTag>)
    //        {
    //            var origin = tag.LoadIntVec3("OriginGlobal");

    //            if (this.Contains(origin))
    //            {
    //                var entity = BlockEntity.Create(tag["Entity"]);

    //                foreach (var global in entity.CellsOccupied)
    //                {
    //                    if (this.Contains(global))
    //                        this.SetBlockEntity(entity, global.ToLocal()); // TODO add chunk in map before finishing loading??
    //                    else
    //                    {
    //                        if (this.Map.TryGetChunk(global, out var nchunk))
    //                            nchunk.SetBlockEntity(entity, global.ToLocal());
    //                    }
    //                }
    //            }
    //            else
    //            {
    //                var positions = tag["PositionsLocal"].LoadListVector3();

    //                if (this.Map.TryGetBlockEntity(origin, out var entity))
    //                {
    //                    foreach (var local in positions)
    //                        this.BlockEntitiesByOrigin[local] = entity;
    //                }
    //            }
    //        }
    //}

    //private void WriteBlockEntitiesDistinct(IDataWriter w)
    //{
    //    var distinct = this.GetDistinctBlockEntities();
    //    w.Write(distinct.Count);
    //    foreach (var ent in distinct)
    //    {
    //        var entity = ent.Key;
    //        w.Write(entity.OriginGlobal);
    //        if (this.Contains(entity.OriginGlobal))
    //        {
    //            ent.Key.Write(w);
    //        }
    //        else
    //        {
    //            w.Write(ent.Value); // if this chunk doesnt contain the blockentity origin, only write the local cells that the blockentity appears in
    //        }
    //    }
    //}
    private void WriteBlockEntitiesDistinct(IDataWriter w)
    {
        var distinct = this.GetDistinctBlockEntities();

        w.Write(distinct.Count);

        foreach (var ent in distinct)
        {
            var origin = ent.Key;
            w.Write(origin);

            if (this.Contains(origin))
            {
                if (!this.BlockEntitiesByOrigin.TryGetValue(origin, out var entity))
                    throw new InvalidOperationException(
                        $"Block entity at {origin} is missing from its owning chunk.");

                entity.Write(w);
            }
            else
            {
                w.Write(ent.Value);
            }
        }
    }
    private void ReadBlockEntitiesDistinct(IDataReader r)
    {
        int blockEntityCount = r.ReadInt32();

        for (int i = 0; i < blockEntityCount; i++)
        {
            var originGlobal = r.ReadIntVec3();

            if (this.Contains(originGlobal))
            {
                var entity = BlockEntity.Create(r);
                entity.Map = this.Map;

                this.BlockEntitiesByOrigin[originGlobal] = entity;

                foreach (var global in entity.CellsOccupied)
                {
                    if (this.Contains(global))
                        this.BlockEntitiesByPosition[global.ToLocal()] = originGlobal;
                }
            }
            else
            {
                var positionsLocal = r.ReadListIntVec3();

                foreach (var local in positionsLocal)
                    this.BlockEntitiesByPosition[local] = originGlobal;
            }
        }
    }
    //private void ReadBlockEntitiesDistinct(IDataReader r)
    //{
    //    int blockEntityCount = r.ReadInt32();
    //    for (int i = 0; i < blockEntityCount; i++)
    //    {
    //        var originGlobal = r.ReadIntVec3();
    //        if (this.Contains(originGlobal))
    //        {
    //            var entity = BlockEntity.Create(r);
    //            foreach (var global in entity.CellsOccupied)
    //            {
    //                if (this.Contains(global))
    //                    this.SetBlockEntity(entity, global.ToLocal());
    //                else
    //                {
    //                    if (this.Map.TryGetChunk(global, out var nchunk))
    //                        nchunk.SetBlockEntity(entity, global.ToLocal());
    //                }
    //            }
    //        }
    //        else
    //        {
    //            var positionsLocal = r.ReadListIntVec3();

    //            if (this.Map.TryGetBlockEntity(originGlobal, out var entity))
    //                foreach (var local in positionsLocal)
    //                    this.BlockEntitiesByOrigin[local] = entity;
    //        }
    //    }
    //}

    public static void Compress(Stream stream, string filename)
    {
        using (stream)
        {
            stream.Position = 0;
            using FileStream outFile = File.Create(filename);
            using GZipStream zip = new(outFile, CompressionMode.Compress);
            stream.CopyTo(zip);
        }
    }
    public static MemoryStream Decompress(FileStream compressed)
    {
        using (compressed)
        {
            using GZipStream decompress = new(compressed, CompressionMode.Decompress);
            MemoryStream memory = new MemoryStream();
            decompress.CopyTo(memory);
            memory.Position = 0;
            return memory;
        }
    }
    public static byte[] DecompressAll(FileStream compressed)
    {
        byte[] buffer;
        using (GZipStream decompress = new(compressed, CompressionMode.Decompress))
        {
            using MemoryStream memory = new();
            decompress.CopyTo(memory);
            memory.Position = 0;
            buffer = new byte[memory.Length];
            memory.Read(buffer, 0, buffer.Length);
        }
        return buffer;
    }
    public static string GetFilename(Vector2 pos)
    {
        return pos.X.ToString() + "." + pos.Y.ToString() + ".chunk.sat";
    }
    public static string GetDirName(Vector2 pos)
    {
        return pos.X.ToString() + "." + pos.Y.ToString() + "/";
    }
    #endregion


    #region Serialization
    public static Chunk Create(MapBase map, IDataReader reader)
    {
        var chunk = new Chunk() { Map = map };
        chunk.Read(reader);
        return chunk;
    }
    public static Chunk Create(IDataReader reader)
    {
        Chunk chunk = new();
        chunk.Read(reader);
        return chunk;
    }
    public void Write(IDataWriter writer)
    {
        writer.Write(this.MapCoords);
        writer.Write(this.LightValid);
        writer.Write(this.EdgesValid);

        var serializer = new ChunkSerializer();
        serializer.Serialize(this, writer);

        // save only entity refids, for entities to be claimed from the world entity registry during deserialization
        var refids = this.Entities.Select(o => o.RefId).ToList();
        if (refids.Any(c => c == 0))
            throw new Exception();
        writer.Write(refids);

        this.WriteBlockEntitiesDistinct(writer);
        //for (int j = 0; j < Size; j++)
        //    for (int i = 0; i < Size; i++)
        //        writer.Write(this.HeightMap[i][j]);

        //for (int j = 0; j < this.HeightMap.Length; j++)
        //    writer.Write(this.HeightMap[j]);

        swWriteLight.Start();
        //this.Light.WriteImmutable(writer);
        writer.Write(this.SkyLight);
        writer.Write(this.BlockLight);
        swWriteLight.Stop();
    }
    static public Stopwatch swWriteLight = new();
    static public Stopwatch swReadLight = new();
    void Read(IDataReader reader)
    {
        this.MapCoords = reader.ReadIntVec2();

        this.LightValid = reader.ReadBoolean();
        this.EdgesValid = reader.ReadBoolean();

        this.InitCells();

        var serializer = new ChunkSerializer();
        serializer.Deserialize(this, reader);

        var entityRefIds = reader.ReadListEntityRefId();
        foreach (var refId in entityRefIds)
            this.Add(this.Map.World.Resolve(refId));
        this.ReadBlockEntitiesDistinct(reader);
        //for (int j = 0; j < Size; j++)
        //    for (int i = 0; i < Size; i++)
        //        this.HeightMap[i][j] = reader.ReadInt32();
        //for (int j = 0; j < this.HeightMap.Length; j++)
        //    this.HeightMap[j] = reader.ReadInt32();
        this.UpdateHeightMap();
        swReadLight.Start();
        this.SkyLight = reader.ReadBytes(Volume);
        this.BlockLight = reader.ReadBytes(Volume);
        //this.Light.ReadImmutable(reader);
        swReadLight.Stop();

    }


    #endregion

}