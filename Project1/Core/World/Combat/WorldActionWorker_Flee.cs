using Project1.Core.Entities.Actors;
using Project1.Core.World.Actions;
using System;

namespace Project1.Core.World.Combat;

internal sealed record WorldActionData_Flee : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Flee;
}

internal sealed class WorldActionWorker_Flee : WorldActionWorker
{

    internal override void Resolve(Actor actor, WorldActionData data) =>
        CombatSystem.AttemptFlee(actor);

    internal override Type DataType => typeof(WorldActionData_Flee);
}
