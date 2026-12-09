using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_Loot : WorldActionData, IEntityTargetedWorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Loot;

    internal required EntityRefId[] Loot;

    public required EntityRefId TargetId { get; internal set; }

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(this.TargetId);
        //w.Write(Loot);
    }

    protected override void ReadInt(IDataReader r)
    {
        this.TargetId = r.ReadEntityRefId();
        //this.Loot = r.ReadArrayEntityRefId();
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
        //var items = actor.World.Resolve(typed.Loot);
        //foreach (var treasure in items)
        //    actor.Inventory.InsertAndClaim(treasure);
        //actor.AI.State.Log.Write($"Treasure found! {string.Join(",", items.Select(i => $"[{i.Name}]"))}");
    }

    static public void Begin(Actor actor, EntityRefId[] loot) => 
        WorldActionSystem.Begin(actor, new WorldActionData_Loot { Loot = loot, TargetId = EntityRefId.Null });

    static public void Begin(Actor actor, EntityRefId target) => 
        WorldActionSystem.Begin(actor, new WorldActionData_Loot { Loot = [], TargetId = target });
}
