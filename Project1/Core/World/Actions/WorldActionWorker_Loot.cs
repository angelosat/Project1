using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.World.Actions;

//internal sealed record WorldActionData_Loot(Actor Actor) : WorldActionData(Actor)
internal sealed record WorldActionData_Loot : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Loot;

    internal required EntityRefId[] Loot;

    internal required EntityRefId LootTargetId;

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(Loot);
    }

    protected override void ReadInt(IDataReader r)
    {
        this.Loot = r.ReadArrayEntityRefId();
    }
}

internal sealed class WorldActionWorker_Loot : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_Loot);

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        //var actor = data.Actor;
        var typed = (WorldActionData_Loot)data;
        var items = actor.World.Resolve(typed.Loot);
        foreach (var treasure in items)
            actor.Inventory.InsertAndClaim(treasure);
        actor.AI.State.Log.Write($"Treasure found! {string.Join(",", items.Select(i => $"[{i.Name}]"))}");
    }

    static public void Begin(Actor actor, EntityRefId[] loot)
        //=> (actor.World as StaticWorld).Actions.Begin(actor, new WorldActionData_Loot { Loot = loot, LootTargetId = EntityRefId.Null });
        => WorldActionSystem.Begin(actor, new WorldActionData_Loot { Loot = loot, LootTargetId = EntityRefId.Null });

    static public void Begin(Actor actor, EntityRefId target)
      //=> (actor.World as StaticWorld).Actions.Begin(actor, new WorldActionData_Loot { Loot = [], LootTargetId = target });
      => WorldActionSystem.Begin(actor, new WorldActionData_Loot { Loot = [], LootTargetId = target });
}
