using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Gear;
using Project1.Core.Helpers;
using Project1.Core.Stats;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Tools;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Tool : ItemRoleWorker<ItemRoleWorker_Tool.Key>
{
    internal sealed record Key(ToolUseDef ToolUse) : ItemRoleKey(ItemRoleDefOf.Tool)
    {
        protected override void WriteInt(IDataWriter w)
            => w.Write(this.ToolUse);

        internal static ItemRoleKey Create(IDataReader r)
            => new Key(r.ReadDef<ToolUseDef>());
    }

    ToolUseDef ToolUse;

    public ItemRoleWorker_Tool(ToolUseDef toolUse)
    {
        this.ToolUse = toolUse;
    }

    public ItemRoleWorker_Tool()
    {
        
    }

    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
    {
        var task = actor.AI.State.Behavior?.Plan;
        if (task is null)
            return 0;
        var interaction = task.Def.Interaction;
        if (interaction is null)
            return 0;
        var durability = item.Resources.View(ResourceDefOf.Durability);
        if (durability.Value == 0)
            return -100;
        //if (durability.Percentage < 1)
        //        return (int)(100 * (durability.Percentage - 1));
        var tooluse = interaction.ToolUse;
        if (tooluse == key.ToolUse)
            return 100;
        return -100;
    }

    public override int GetSituationalScore(Actor actor, Entity item)
    {
        var task = actor.AI.State.Behavior?.Plan;
        if (task is null)
            return 0;
        var interaction = task.Def.Interaction;
        if (interaction is null)
            return 0;
        var durability = item.Resources.View(ResourceDefOf.Durability);
        if (durability.Value == 0)
            return -100;
        //if (durability.Percentage < 1)
        //        return (int)(100 * (durability.Percentage - 1));
        var tooluse = interaction.ToolUse;
        if (tooluse == this.ToolUse)
            return 100;
        return -100;
    }
    
    public override int GetInventoryScore(Actor actor, Entity item)
    {
        if (item.Def != ItemDefOf.Gear)
            return -1;
        if (item.Profile is not GearProfileDef toolProfile)
            return -1;
        if (toolProfile.ToolUse != this.ToolUse)
            return -1;
        return (int)StatDefOf.ItemPower.CalculateFor(item);
    }

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        if (item.Def != ItemDefOf.Gear)
            yield break;
        if (item.Profile is not GearProfileDef toolProfile)
            yield break;
        if (toolProfile.ToolUse is null)
            yield break;
        var value = item.ToolComponent.GetAttribute(GearAttributeDefOf.Damage);
        yield return (new Key(toolProfile.ToolUse), value);
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.Create(r);

   
}
