using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;

#nullable enable

namespace Project1.Core.Systems.Effects;

public readonly record struct EffectSchedule
    : ISerializableNewNew<EffectSchedule>
{
    //public const int IndefiniteTickCount = -1;
    public override string ToString() => 
        this.IsInstant ? 
        string.Empty :
        $"every {this.TickInterval.FormatRealTime()} for {(this.TickInterval * this.TickCount).FormatRealTime()}";

    public bool IsInstant { get; }
    public SimulationDuration TickInterval { get; }
    public int TickCount { get; }

    private EffectSchedule(
        bool isInstant,
        SimulationDuration tickInterval,
        int tickCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(tickCount, Ticks.Indefinite);

        if (isInstant)
        {
            if (tickCount != 0 || !tickInterval.IsInfinite)
                throw new ArgumentException("An instant schedule cannot have a tick interval or tick count.");
        }
        else
        {
            ArgumentOutOfRangeException.ThrowIfZero(tickCount);

            if (!tickInterval.IsInfinite && tickInterval <= SimulationDuration.Zero)
                throw new ArgumentOutOfRangeException(nameof(tickInterval));

            if (tickInterval.IsInfinite && tickCount != Ticks.Indefinite)
                throw new ArgumentException("An infinite tick interval requires an indefinite tick count.");
        }

        IsInstant = isInstant;
        TickInterval = tickInterval;
        TickCount = tickCount;
    }

    public static EffectSchedule Instant => new(
        true,
        SimulationDuration.Infinite,
        0);

    public static EffectSchedule Timed(
        SimulationDuration tickInterval,
        int tickCount) => new(
            false,
            tickInterval,
            tickCount);

    public static EffectSchedule Permanent(
        SimulationDuration tickInterval) => new(
            false,
            tickInterval,
            Ticks.Indefinite);

    public IDataWriter Write(IDataWriter w)
        => w.Write(this.IsInstant)
            .Write(this.TickInterval)
            .Write(this.TickCount);

    public static EffectSchedule Create(IDataReader r)
        => new(isInstant: r.ReadBoolean(),
               tickInterval: r.ReadInt32(),
               tickCount: r.ReadInt32());
}

//public readonly record struct EffectSchedule : ISerializableNewNew<EffectSchedule>
//{
//    public const int IndefiniteTickCount = -1;
//    public bool IsInstant { get; init; }
//    public SimulationDuration TickInterval { get; init; }
//    public int TickCount { get; init; }

//    public static EffectSchedule Instant => new()
//    {
//        IsInstant = true
//    };

//    public static EffectSchedule Timed(
//        SimulationDuration tickInterval,
//        int tickCount) => new()
//        {
//            TickInterval = tickInterval,
//            TickCount = tickCount
//        };

//    public static EffectSchedule Permanent(
//        SimulationDuration tickInterval) => new()
//        {
//            TickInterval = tickInterval,
//            TickCount = IndefiniteTickCount
//        };

//    public IDataWriter Write(IDataWriter w)
//        => w.Write(IsInstant)
//            .Write(TickInterval)
//            .Write(TickCount);

//    public static EffectSchedule Create(IDataReader r)
//        => new()
//        {
//            IsInstant = r.ReadBoolean(),
//            TickInterval = r.ReadInt32(),
//            TickCount = r.ReadInt32()
//        };
//}
