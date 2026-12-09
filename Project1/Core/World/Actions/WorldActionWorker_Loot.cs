using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_Loot : WorldActionData, IEntityTargetedWorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Loot;

    public required EntityRefId TargetId { get; internal set; }

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(this.TargetId);
    }

    protected override void ReadInt(IDataReader r)
    {
        this.TargetId = r.ReadEntityRefId();
    }
}

internal sealed class WorldActionWorker_Loot : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_Loot);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_Loot)data;
        var target = actor.World.Resolve<Actor>(typed.TargetId);
        LootingSystem.Loot(actor, target);
    }
}
