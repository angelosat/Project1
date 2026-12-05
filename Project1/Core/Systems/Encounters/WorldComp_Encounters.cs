using Project1.Core.Simulation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project1.Core.Systems.Encounters;

internal class WorldComp_Encounters : WorldComp
{
    int NextEncounterId => ++field;

    readonly Dictionary<int, EncounterRuntime> ActiveEncounters = [];

    public WorldComp_Encounters(WorldBase world) : base(world)
    {

    }

    internal void Add(EncounterRuntime runtime)
    {
        runtime.Id = NextEncounterId;
        this.ActiveEncounters.Add(runtime.Id, runtime);
    }
}
