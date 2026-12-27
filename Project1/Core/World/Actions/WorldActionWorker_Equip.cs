using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems;
using Project1.Core.Systems.Inventory;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_Equip : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Equip;

    internal required EquipStatusDecision Decision;

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(this.Decision.ItemId);
        w.Write(this.Decision.Delta);
    }

    protected override void ReadInt(IDataReader r)
    {
        this.Decision.ItemId = r.ReadEntityRefId();
        this.Decision.Delta = r.ReadInt32();
    }
}

internal sealed class WorldActionWorker_Equip : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_Equip);

    public static (WorldActionDef, WorldActionData) Create(Actor actor, EquipStatusDecision decision)
        => (WorldActionDefOf.Equip, new WorldActionData_Equip { Decision = decision });

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_Equip)data;
        var item = actor.World.Resolve(typed.Decision.ItemId);
        if (typed.Decision.IsEquip)
            actor.Gear.EquipToggle(item);
        else if (typed.Decision.IsUnequip)
            actor.Inventory.Unequip(item);
    }
}

