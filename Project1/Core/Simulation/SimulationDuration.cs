using System;
using System.Collections.Generic;

namespace Project1.Core.Simulation;

public record struct SimulationDuration(int Value)
{
    public static SimulationDuration Infinite => new(-1);
    public static SimulationDuration Zero => new(0);
    public readonly bool IsInfinite => Value == -1;
    public static implicit operator int(SimulationDuration d) => d.Value;
    public static implicit operator SimulationDuration(int ticks) => new() { Value = ticks };

    public static SimulationDuration operator *(SimulationDuration duration, int multiplier)
        => new(duration.Value * multiplier);

    public static SimulationDuration operator *(int multiplier, SimulationDuration duration)
        => duration * multiplier;

    public readonly TimeSpan ToRealTime()
        => TimeSpan.FromSeconds(Ticks.PerGameSecond * this.Value);

    public readonly string FormatRealTime()
    {
        List<string> final = new(3);
        var span = this.ToRealTime();

        //if (span.Days > 0) final.Add($"{span.Days} d");
        //if (span.Hours > 0) final.Add($"{span.Hours} h");
        //if (span.Minutes > 0) final.Add($"{span.Minutes} m");
        //if (span.Seconds > 0) final.Add($"{span.Seconds} s");

        if (span.Days > 0) final.Add($"{span.Hours / 24} d");
        if (span.Hours > 0) final.Add($"{span.Hours} m");
        if (span.Minutes > 0) final.Add($"{span.Minutes} s");
        else if (span.Seconds > 0) final.Add($"{span.Seconds / 60f:0.#} s");
        //if (span.Seconds > 0) final.Add($"{span.Seconds} s");

        return string.Join(" ", final);
    }
}
