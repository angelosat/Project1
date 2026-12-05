using Project1.Core.Entities.Actors;
using Project1.Core.World.Frontiers;
using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_Exploration : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Explore;
}


internal class WorldActionWorker_Exploration : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_Exploration);

    //internal static (WorldActionDef action, WorldActionData data) Create(Actor actor)
    //    => (WorldActionDefOf.Explore, new(actor));

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        //WorldRoomSystem.Explore(data.Frontier, data.Actor);
        //(FrontierManager)data.
        ((FrontierManager)actor.Frontier.World.Space).Explore(actor.Frontier, actor);
    }
}
