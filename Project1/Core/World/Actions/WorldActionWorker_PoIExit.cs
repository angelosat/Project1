using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.World.Frontiers;
using System;

namespace Project1.Core.World.Actions;

internal class WorldActionWorker_PoIExit : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        ((FrontierManager)actor.Frontier.World.Space).ActorPoIExit(actor);
    }

    internal override string GetStatusText(WorldActionRuntime runtime)
        => $"Exiting {((StaticWorld)runtime.Actor.World).Frontiers.GetPoi(runtime.Actor).Def.LabelReadable}";
}
