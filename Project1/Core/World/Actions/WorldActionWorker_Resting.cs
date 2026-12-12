using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Needs;
using System;

namespace Project1.Core.World.Actions;

internal record WorldActionData_Resting : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Rest;
}

internal class WorldActionWorker_Resting : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_Resting);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        actor.AI.State.Log.Write($"I have rested a little bit");
        actor.Needs.ApplyAccumulatorDelta(NeedDefOf.Energy, +5);
    }
}
