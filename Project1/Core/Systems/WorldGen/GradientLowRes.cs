using Project1.Core.Simulation;
using Project1.Framework.Helpers;
using System;

namespace Project1.Core.Systems.WorldGen;

class GradientLowRes
{
    const int Resolution = 8;

    static readonly WorldSeed Hash = "gradient".GetStableHash();//.GetHashCode();

    readonly double[,,] noiseCache =
        new double[Chunk.Size / Resolution + 1,
        Chunk.Size / Resolution + 1,
        MapBase.MaxHeight / Resolution + 1];

    readonly bool[,,] noiseCacheInitialized =
        new bool[Chunk.Size / Resolution + 1,
        Chunk.Size / Resolution + 1,
        MapBase.MaxHeight / Resolution + 1];

    readonly byte[] Seed;

    readonly int StartX, StartY;

    readonly int Turbulence = 1;

    public int timessampled = 0;

    public WorldBase World;

    public GradientLowRes(WorldBase world, Chunk chunk, int turb = 1)
    {
        this.World = world;
        this.StartX = chunk.Start.X;
        this.StartY = chunk.Start.Y;
        this.Seed = BitConverter.GetBytes(WorldSeed.Mix(this.World.Seed, Hash));
        this.Turbulence = turb;
    }

    public GradientLowRes(WorldBase world, int startX, int startY, int turb = 1)
    {
        this.World = world;
        this.StartX = startX;
        this.StartY = startY;
        this.Seed = BitConverter.GetBytes(WorldSeed.Mix(this.World.Seed, Hash));
        this.Turbulence = turb;
    }

    //private double linearInterpolate3d(double xm_ym_zm, double xp_ym_zm, double xm_yp_zm, double xp_yp_zm,
    //                                    double xm_ym_zp, double xp_ym_zp, double xm_yp_zp, double xp_yp_zp,
    //                                    double x, double y, double z)
    //{
    //    return (xm_ym_zm * (1 - x) * (1 - y) * (1 - z)) + (xp_ym_zm * x * (1 - y) * (1 - z)) + (xm_yp_zm * (1 - x) * y * (1 - z)) + (xp_yp_zm * x * y * (1 - z)) +
    //            (xm_ym_zp * (1 - x) * (1 - y) * z) + (xp_ym_zp * x * (1 - y) * z) + (xm_yp_zp * (1 - x) * y * z) + (xp_yp_zp * x * y * z);
    //}
    private static double Lerp(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    private double linearInterpolate3d(
        double xm_ym_zm, double xp_ym_zm,
        double xm_yp_zm, double xp_yp_zm,
        double xm_ym_zp, double xp_ym_zp,
        double xm_yp_zp, double xp_yp_zp,
        double x, double y, double z)
    {
        var z0 = Lerp(
            Lerp(xm_ym_zm, xp_ym_zm, x),
            Lerp(xm_yp_zm, xp_yp_zm, x),
            y);

        var z1 = Lerp(
            Lerp(xm_ym_zp, xp_ym_zp, x),
            Lerp(xm_yp_zp, xp_yp_zp, x),
            y);

        return Lerp(z0, z1, z);
    }

    double SampleNoiseAt(int i, int j, int k)
    {
        int ix = i / Resolution;
        int iy = j / Resolution;
        int iz = k / Resolution;

        if (this.noiseCacheInitialized[ix, iy, iz])
            return this.noiseCache[ix, iy, iz];

        var sample = this.GenerateGradient(
            this.StartX + i,
            this.StartY + j,
            k);

        this.noiseCache[ix, iy, iz] = sample;
        this.noiseCacheInitialized[ix, iy, iz] = true;
        this.timessampled++;

        return sample;
    }

    public double GenerateGradient(int x, int y, int z)
    {
        double grad = 0;
        int octaves = 8;// 6;
        for (int k = 0; k < octaves; k++)
        {
            //double kk = Math.Pow(2, octaves - k);
            var kk = 1 << (octaves - k);
            var f = 1 << k;
            grad += this.Turbulence * Generator.Perlin3D(x, y, z, f, this.Seed) / kk;

        }
        return grad / octaves;
    }

    public double GetGradient(int i, int j, int k)
    {
        var res = Resolution;
        var x1 = res * (i / res);
        var x2 = x1 + res;
        var y1 = res * (j / res);
        var y2 = y1 + res;
        var z1 = res * (k / res);
        var z2 = z1 + res;
        var dx = (i % Resolution) / (float)Resolution;
        var dy = (j % Resolution) / (float)Resolution;
        var dz = (k % Resolution) / (float)Resolution;

        var noise = this.linearInterpolate3d(
            this.SampleNoiseAt(x1, y1, z1), this.SampleNoiseAt(x2, y1, z1),
            this.SampleNoiseAt(x1, y2, z1), this.SampleNoiseAt(x2, y2, z1),
            this.SampleNoiseAt(x1, y1, z2), this.SampleNoiseAt(x2, y1, z2),
            this.SampleNoiseAt(x1, y2, z2), this.SampleNoiseAt(x2, y2, z2),
            dx, dy, dz
            );

        return noise;
    }

    public double GetGradientSlow(int x, int y, int z)
    {
        double grad = 0;
        int octaves = 8;
        for (int k = 0; k < octaves; k++)
        {
            double kk = Math.Pow(2, k);
            grad += Generator.Perlin3D(x, y, z, 0x100 >> k, this.Seed) / kk;
        }
        return grad / octaves;
    }
}
