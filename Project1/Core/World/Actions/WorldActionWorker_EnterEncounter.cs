using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Encounters;
using System;

namespace Project1.Core.World.Actions;

internal sealed class WorldActionWorker_EnterEncounter : WorldActionWorker
{

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_EnterEncounter)data;
        var world = (StaticWorld)actor.World;
        var config = typed.Config;
        //var id = EncounterSystem.RequestNewEncounter(world, config);
        //EncounterSystem.Join(world, actor, id);
        EncounterSystem.Start(world, actor, config);
    }

    internal override Type DataType => typeof(WorldActionData_EnterEncounter);
}
