using Project1.Core.Simulation;

namespace Project1.Core.Systems.Encounters;

struct DamageRecord
{
    internal float LastHit;

    internal float MaxHit;

    required internal EntityRefId Source;

    required internal SimulationTick Start;

    internal float TotalDamage;

    internal readonly float Dps(SimulationTick now)
    //=> (float)(this.TotalDamage / (now - Start).ToRealTime().TotalSeconds);
    {
        var seconds = (now - this.Start).ToRealTime().TotalSeconds;
        return seconds > 0 ? (float)(this.TotalDamage / seconds) : 0f;
    }
}
