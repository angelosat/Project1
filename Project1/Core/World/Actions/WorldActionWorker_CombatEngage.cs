using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Encounters;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

internal sealed class WorldActionWorker_CombatEngage : WorldActionWorker
{

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_CombatEngage)data;
        var world = (StaticWorld)actor.World;
        var other = world.Resolve<Actor>(typed.TargetId);
        EncounterSystem.Join(world, actor, other);
    }

    internal override Type DataType => typeof(WorldActionData_CombatEngage);

    public static (WorldActionDef, WorldActionData) Create(Actor actor, EntityRefId targetId)
        => (WorldActionDefOf.Combat, new WorldActionData_CombatEngage { TargetId = targetId });
}
