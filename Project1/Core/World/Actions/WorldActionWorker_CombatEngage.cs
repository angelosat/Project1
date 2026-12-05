using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

//internal sealed record WorldActionData_CombatEngage(Actor Actor) : WorldActionData(Actor)
internal sealed record WorldActionData_CombatEngage : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Combat;

    internal required EntityRefId TargetId;

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(TargetId);
    }

    protected override void ReadInt(IDataReader r)
    {
        TargetId = r.ReadEntityRefId();
    }
}

internal sealed class WorldActionWorker_CombatEngage : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_CombatEngage);

    public static (WorldActionDef, WorldActionData) Create(Actor actor, EntityRefId targetId)
        => (WorldActionDefOf.Combat, new WorldActionData_CombatEngage/*(actor)*/ { TargetId = targetId });

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = data as WorldActionData_CombatEngage;
        var world = (StaticWorld)actor.World;
        var other = world.Resolve<Actor>(typed.TargetId);
        world.Combat.Engage(actor, other);
    }
}
