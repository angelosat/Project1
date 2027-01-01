using Project1.Framework;
using System;
using System.Collections.Specialized;
using System.Linq;

namespace Project1.Core.Simulation;

internal static class CellDataDeclaration
{
    internal static readonly BitVector32.Section Valid;
    internal static readonly int ValidMask;

    internal static readonly BitVector32.Section Discovered;
    internal static readonly int DiscoveredMask;

    internal static readonly BitVector32.Section Orientation;
    internal static readonly int OrientationMask;

    internal static readonly BitVector32.Section Variation;
    internal static readonly int VariationMask;

    internal static readonly BitVector32.Section Luminance;
    internal static readonly int LuminanceMask;

    internal static readonly BitVector32.Section BlockData;
    internal static readonly int BlockDataMask;

    internal static readonly BitVector32.Section OriginX;
    internal static readonly int OriginXMask;

    internal static readonly BitVector32.Section OriginY;
    internal static readonly int OriginYMask;

    internal static readonly BitVector32.Section OriginZ;
    internal static readonly int OriginZMask;

    internal static readonly BitVector32.Section Damage;
    internal static readonly int DamageMask;

    static CellDataDeclaration()
    {
        Valid = BitVector32.CreateSection(1);
        ValidMask = Valid.Mask << Valid.Offset;

        Discovered = BitVector32.CreateSection(1, Valid);
        DiscoveredMask = Discovered.Mask << Discovered.Offset;

        Orientation = BitVector32.CreateSection(3, Discovered);
        OrientationMask = Orientation.Mask << Orientation.Offset;

        Variation = BitVector32.CreateSection(3, Orientation);
        VariationMask = Variation.Mask << Variation.Offset;

        Luminance = BitVector32.CreateSection(15, Variation);
        LuminanceMask = Luminance.Mask << Luminance.Offset;

        BlockData = BitVector32.CreateSection(15, Luminance);
        BlockDataMask = BlockData.Mask << BlockData.Offset;

        OriginX = BitVector32.CreateSection(2, BlockData);
        OriginXMask = OriginX.Mask << OriginX.Offset;

        OriginY = BitVector32.CreateSection(2, OriginX);
        OriginYMask = OriginY.Mask << OriginY.Offset;

        OriginZ = BitVector32.CreateSection(2, OriginY);
        OriginZMask = OriginZ.Mask << OriginZ.Offset;

        Damage = BitVector32.CreateSection(Chunk.BlockHitPointsMax, OriginZ);
        DamageMask = Damage.Mask << Damage.Offset;
    }
}

internal static class CellData
{
    public const int BlockHitPointsMax = 4;
    static readonly BitVector32.Section _valid = BitVector32.CreateSection(1); //1 bits
    static readonly BitVector32.Section _discovered = BitVector32.CreateSection(1, _valid); //1 bits
    static readonly int _discoveredMask = _discovered.Mask << _discovered.Offset;
    static readonly BitVector32.Section _orientation = BitVector32.CreateSection(3, _discovered); //2 bits
    static readonly BitVector32.Section _variation = BitVector32.CreateSection(3, _orientation); //2 bits
    static readonly BitVector32.Section _luminance = BitVector32.CreateSection(15, _variation); //4 bits
    static readonly BitVector32.Section _blockData = BitVector32.CreateSection(15, _luminance); //4 bits // sum: 14bits
    static readonly BitVector32.Section _originx = BitVector32.CreateSection(2, _blockData); //2 bits // sum: 16bits
    static readonly BitVector32.Section _originy = BitVector32.CreateSection(2, _originx); //2 bits // sum: 18bits
    static readonly BitVector32.Section _originz = BitVector32.CreateSection(2, _originy); //2 bits // sum: 20bits
    static readonly BitVector32.Section _damage = BitVector32.CreateSection(BlockHitPointsMax, _originz); //3 bits // sum: 23bits

    private static bool SetValue(int[] data, int index, int mask, int offset, int value)
    {
        int current = data[index];
        int updated = (current & ~mask) | ((value << offset) & mask);

        if (current == updated)
            return false;

        data[index] = updated;
        return true;
    }

    internal static bool SetDiscovered(int[] data, int index, bool value)
    {
        int current = data[index];
        int updated = value
            ? current | CellDataDeclaration.DiscoveredMask
            : current & ~CellDataDeclaration.DiscoveredMask;

        if (current == updated)
            return false;

        data[index] = updated;
        return true;
    }

    internal static bool SetOrientation(int[] data, int index, int value)
        => SetValue(data, index,
            CellDataDeclaration.OrientationMask,
            CellDataDeclaration.Orientation.Offset, value);

    internal static bool SetVariation(int[] data, int index, int value)
        => SetValue(data, index,
            CellDataDeclaration.VariationMask,
            CellDataDeclaration.Variation.Offset, value);

    internal static bool SetLuminance(int[] data, int index, byte value)
        => SetValue(data, index,
            CellDataDeclaration.LuminanceMask,
            CellDataDeclaration.Luminance.Offset, value);

    internal static bool SetBlockData(int[] data, int index, byte value)
        => SetValue(data, index,
            CellDataDeclaration.BlockDataMask,
            CellDataDeclaration.BlockData.Offset, value);

    internal static bool SetDamage(int[] data, int index, int value)
        => SetValue(data, index,
            CellDataDeclaration.DamageMask,
            CellDataDeclaration.Damage.Offset, value);

    internal static bool SetOriginX(int[] data, int index, int value)
    => SetValue(data, index,
        CellDataDeclaration.OriginXMask,
        CellDataDeclaration.OriginX.Offset, value);

    internal static bool SetOriginY(int[] data, int index, int value)
        => SetValue(data, index,
            CellDataDeclaration.OriginYMask,
            CellDataDeclaration.OriginY.Offset, value);

    internal static bool SetOriginZ(int[] data, int index, int value)
        => SetValue(data, index,
            CellDataDeclaration.OriginZMask,
            CellDataDeclaration.OriginZ.Offset, value);

    internal static bool GetDiscovered(int data)
        => (data & _discoveredMask) != 0;

    internal static int GetOrientation(int data)
        => data >> _orientation.Offset & _orientation.Mask;

    internal static int GetVariation(int data)
        => data >> _variation.Offset & _variation.Mask;

    internal static byte GetLuminance(int data)
        => (byte)(data >> _luminance.Offset & _luminance.Mask);

    internal static byte GetBlockData(int data)
        => (byte)(data >> _blockData.Offset & _blockData.Mask);

    internal static int GetDamage(int data)
        => (byte)(data >> _damage.Offset & _damage.Mask);

    //internal static int Create(bool discovered, int orientation, int variation, byte luminance, int damage, byte blockdata)
    //    =>

    //static int GetOriginX(int data)
    //=> data >> CellDataDeclaration.OriginX.Offset
    //    & CellDataDeclaration.OriginX.Mask;

    //static int GetOriginY(int data)
    //    => data >> CellDataDeclaration.OriginY.Offset
    //        & CellDataDeclaration.OriginY.Mask;

    //static int GetOriginZ(int data)
    //    => data >> CellDataDeclaration.OriginZ.Offset
    //        & CellDataDeclaration.OriginZ.Mask;

    internal static IntVec3 GetOriginOffset(int data)
    => new(
        DecodeOriginOffset((data & CellDataDeclaration.OriginXMask)
            >> CellDataDeclaration.OriginX.Offset),
        DecodeOriginOffset((data & CellDataDeclaration.OriginYMask)
            >> CellDataDeclaration.OriginY.Offset),
        DecodeOriginOffset((data & CellDataDeclaration.OriginZMask)
            >> CellDataDeclaration.OriginZ.Offset));
    private static int SetValue(int data, int mask, int offset, int value)
        => (data & ~mask) | ((value << offset) & mask);
    internal static bool SetOriginOffset(int[] data, int index, IntVec3 value)
    {
        int current = data[index];

        int updated = current;
        updated = SetValue(updated, CellDataDeclaration.OriginXMask,
            CellDataDeclaration.OriginX.Offset, EncodeOriginOffset(value.X));
        updated = SetValue(updated, CellDataDeclaration.OriginYMask,
            CellDataDeclaration.OriginY.Offset, EncodeOriginOffset(value.Y));
        updated = SetValue(updated, CellDataDeclaration.OriginZMask,
            CellDataDeclaration.OriginZ.Offset, EncodeOriginOffset(value.Z));

        if (current == updated)
            return false;

        data[index] = updated;
        return true;
    }
    private static int DecodeOriginOffset(int value)
    => value == 3 ? -1 : value;
    private static int EncodeOriginOffset(int value)
=> value == -1 ? 3 : value;

    internal static int CreateData(bool discovered, int orientation, int variation, byte luminance, int damage, byte blockData)
    {
        var data = new BitVector32();

        data[_discovered] = discovered ? 1 : 0;
        data[_orientation] = orientation;
        data[_variation] = variation;
        data[_luminance] = luminance;
        data[_damage] = damage;
        data[_blockData] = blockData;

        return data.Data;
    }
}


//using System;
//using System.Collections.Specialized;
//using System.Linq;

//namespace Project1.Core.Simulation;

//internal static class CellDataDeclaration
//{
//    internal static readonly BitVector32.Section Valid;
//    internal static readonly int ValidMask;

//    internal static readonly BitVector32.Section Discovered;
//    internal static readonly int DiscoveredMask;

//    internal static readonly BitVector32.Section Orientation;
//    internal static readonly int OrientationMask;

//    internal static readonly BitVector32.Section Variation;
//    internal static readonly int VariationMask;

//    internal static readonly BitVector32.Section Luminance;
//    internal static readonly int LuminanceMask;

//    internal static readonly BitVector32.Section BlockData;
//    internal static readonly int BlockDataMask;

//    internal static readonly BitVector32.Section OriginX;
//    internal static readonly int OriginXMask;

//    internal static readonly BitVector32.Section OriginY;
//    internal static readonly int OriginYMask;

//    internal static readonly BitVector32.Section OriginZ;
//    internal static readonly int OriginZMask;

//    internal static readonly BitVector32.Section Damage;
//    internal static readonly int DamageMask;

//    static CellDataDeclaration()
//    {
//        Valid = BitVector32.CreateSection(1);
//        ValidMask = Valid.Mask << Valid.Offset;

//        Discovered = BitVector32.CreateSection(1, Valid);
//        DiscoveredMask = Discovered.Mask << Discovered.Offset;

//        Orientation = BitVector32.CreateSection(3, Discovered);
//        OrientationMask = Orientation.Mask << Orientation.Offset;

//        Variation = BitVector32.CreateSection(3, Orientation);
//        VariationMask = Variation.Mask << Variation.Offset;

//        Luminance = BitVector32.CreateSection(15, Variation);
//        LuminanceMask = Luminance.Mask << Luminance.Offset;

//        BlockData = BitVector32.CreateSection(15, Luminance);
//        BlockDataMask = BlockData.Mask << BlockData.Offset;

//        OriginX = BitVector32.CreateSection(2, BlockData);
//        OriginXMask = OriginX.Mask << OriginX.Offset;

//        OriginY = BitVector32.CreateSection(2, OriginX);
//        OriginYMask = OriginY.Mask << OriginY.Offset;

//        OriginZ = BitVector32.CreateSection(2, OriginY);
//        OriginZMask = OriginZ.Mask << OriginZ.Offset;

//        Damage = BitVector32.CreateSection(Chunk.BlockHitPointsMax, OriginZ);
//        DamageMask = Damage.Mask << Damage.Offset;
//    }
//}

//internal static class CellData
//{
//    public const int BlockHitPointsMax = 4;
//    static readonly BitVector32.Section _valid = BitVector32.CreateSection(1); //1 bits
//    static readonly BitVector32.Section _discovered = BitVector32.CreateSection(1, _valid); //1 bits
//    static readonly int _discoveredMask = _discovered.Mask << _discovered.Offset;
//    static readonly BitVector32.Section _orientation = BitVector32.CreateSection(3, _discovered); //2 bits
//    static readonly BitVector32.Section _variation = BitVector32.CreateSection(3, _orientation); //2 bits
//    static readonly BitVector32.Section _luminance = BitVector32.CreateSection(15, _variation); //4 bits
//    static readonly BitVector32.Section _blockData = BitVector32.CreateSection(15, _luminance); //4 bits // sum: 14bits
//    static readonly BitVector32.Section _originx = BitVector32.CreateSection(2, _blockData); //2 bits // sum: 16bits
//    static readonly BitVector32.Section _originy = BitVector32.CreateSection(2, _originx); //2 bits // sum: 18bits
//    static readonly BitVector32.Section _originz = BitVector32.CreateSection(2, _originy); //2 bits // sum: 20bits
//    static readonly BitVector32.Section _damage = BitVector32.CreateSection(BlockHitPointsMax, _originz); //3 bits // sum: 23bits

//    internal static bool GetDiscovered(int data)
//        => (data & _discoveredMask) != 0;

//    internal static int GetOrientation(int data)
//        => data >> _orientation.Offset & _orientation.Mask;

//    internal static int GetVariation(int data)
//        => data >> _variation.Offset & _variation.Mask;

//    internal static byte GetLuminance(int data)
//        => (byte)(data >> _luminance.Offset & _luminance.Mask);

//    internal static byte GetBlockData(int data)
//        => (byte)(data >> _blockData.Offset & _blockData.Mask);

//    internal static int GetDamage(int data)
//        => (byte)(data >> _damage.Offset & _damage.Mask);

//    //internal static int Create(bool discovered, int orientation, int variation, byte luminance, int damage, byte blockdata)
//    //    =>

//    internal static int CreateData(bool discovered, int orientation, int variation, byte luminance, int damage, byte blockData)
//    {
//        var data = new BitVector32();

//        data[_discovered] = discovered ? 1 : 0;
//        data[_orientation] = orientation;
//        data[_variation] = variation;
//        data[_luminance] = luminance;
//        data[_damage] = damage;
//        data[_blockData] = blockData;

//        return data.Data;
//    }
//}
