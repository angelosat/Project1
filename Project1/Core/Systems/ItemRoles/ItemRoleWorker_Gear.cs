using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Tools;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Gear : ItemRoleWorker<ItemRoleWorker_Gear.Key>
{
    internal sealed record Key(GearSlotDef SlotDef, GearAttributeDef AttributeDef) : ItemRoleKey(ItemRoleDefOf.Gear)
    {
        internal static Key CreateInt(IDataReader r)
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

    protected override float GetSituationalEquipScore(Actor actor, Key key, Entity item)
    {
        var profile = (GearProfileDef)item.Profile;
        var gearRole = profile.Role;
        var slot = gearRole.Slot;
        if (slot == GearSlotDefOf.Mainhand)
            return 0; // handled by itemroleworker_tool
        if (slot != key.SlotDef)
            return 0;
        var stat = key.AttributeDef;
        var statValue = item.ToolComponent.GetAttribute(stat);
        return statValue;
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.CreateInt(r);
}
