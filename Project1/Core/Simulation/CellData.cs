using System;
using System.Collections.Specialized;
using System.Linq;

namespace Project1.Core.Simulation;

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
