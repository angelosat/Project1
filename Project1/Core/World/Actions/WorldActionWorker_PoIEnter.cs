using Project1.Core.Entities.Actors;
using Project1.Core.World.Frontiers;
using Project1.Core.World.PointsOfInterest;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_PoiEnter : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.EnterPoI;

    internal required int PoIId;

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(this.PoIId);
    }

    protected override void ReadInt(IDataReader r)
    {
        this.PoIId = r.ReadInt32();
    }
}

internal class WorldActionWorker_PoIEnter : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_PoiEnter);

    static WorldActionData_PoiEnter Typed(WorldActionData data) => (WorldActionData_PoiEnter)data;

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_PoiEnter)data;
        var id = typed.PoIId;
        ((FrontierManager)actor.Frontier.World.Space).ActorPoIEnter(actor, actor.Frontier, id);
    }

    PoIRuntime PoI(WorldActionRuntime runtime) =>
        runtime.Actor.Frontier.PoIs[Typed(runtime.Data).PoIId];

    internal override string GetStatusText(WorldActionRuntime runtime)
        => $"Entering {this.PoI(runtime).Def.LabelReadable}";
}
