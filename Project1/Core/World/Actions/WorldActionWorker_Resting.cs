using Project1.Core.Entities.Actors;
using Project1.Core.Needs;
using System;

namespace Project1.Core.World.Actions;

internal record WorldActionData_Resting(Actor Actor) : WorldActionData(Actor)
{
    internal override WorldActionDef Def => WorldActionDefOf.Rest;
}

internal class WorldActionWorker_Resting : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_Resting);

    internal override void Resolve(WorldActionData data)
    {
        var actor = data.Actor;
        actor.AI.State.Log.Write($"I have rested a little bit");
        actor.Needs.ApplyAccumulatorDelta(NeedDefOf.Energy, +5);
    }
}
