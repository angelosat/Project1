using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Gear;
using Project1.Core.Helpers;
using Project1.Core.Systems.Tools;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Gear : ItemRoleWorker<ItemRoleWorker_Gear.Key>
{
    //GearSlotDef SlotDef;
    //GearAttributeDef AttributeDef;
    //public ItemRoleWorker_Gear(GearSlotDef slotDef, GearAttributeDef attributeDef)
    //{
    //    this.SlotDef = slotDef;
    //    this.AttributeDef = attributeDef;
    //}
    public ItemRoleWorker_Gear()
    {
        
    }
    internal sealed record Key(GearSlotDef SlotDef, GearAttributeDef AttributeDef) : ItemRoleKey(ItemRoleDefOf.Gear)
    {
        internal static Key Create(IDataReader r)
            => new(r.ReadDef<GearSlotDef>(), r.ReadDef<GearAttributeDef>());

        protected override void WriteInt(IDataWriter w)
        {
            w.Write(this.SlotDef);
            w.Write(this.AttributeDef);
        }

        public override string ToString()
            => $"{base.ToString()}:{this.SlotDef.LabelReadable}:{this.AttributeDef.LabelReadable}";
    }

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        if (item.Def != ItemDefOf.Gear)
            yield break;
        if (item.Profile is not GearProfileDef profile)
            yield break;
        var gearRole = profile.Role;
        var slot = gearRole.Slot;
        var comp = item.ToolComponent;
        var attributes = comp.GetAttributes();
        foreach (var (attribute, value) in attributes)
            yield return (new Key(slot, attribute), value);
    }

    public override int GetSituationalScore(Actor actor, Entity item)
    {
        throw new Exception();
        //var profile = (GearProfileDef)item.Profile;
        //var gearRole = profile.Role;
        //var slot = gearRole.Slot;
        //if (slot != SlotDef)
        //    return 0;
        //var stat = AttributeDef;
        //var statValue = item.ToolComponent.GetAttribute(stat);
        //return (int)statValue;
    }

    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
    {
        var profile = (GearProfileDef)item.Profile;
        var gearRole = profile.Role;
        var slot = gearRole.Slot;
        if (slot != key.SlotDef)
            return 0;
        var stat = key.AttributeDef;
        var statValue = item.ToolComponent.GetAttribute(stat);
        return statValue;
    }

    public override int GetInventoryScore(Actor actor, Entity item)
    {
        return 0;

        //if (item.Def != ItemDefOf.Gear)
        //    return -1;
        //if (item.Profile is not GearProfileDef profile)
        //    return -1;
        //if (profile.Role.Slot != SlotDef)
        //    return -1;
        //if (item.ToolComponent.TryGetAttribute(AttributeDef, out var value))
        //    return (int)value;
        //return -1;
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.Create(r);

}
