using Project1.Core.Entities;
using Project1.Core.Systems.ItemRoles;
using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.AI;

internal sealed class Knowledge : Inspectable
{
    readonly Dictionary<ItemRoleKey, HashSet<EntityRefId>> ItemIdsByRole = [];
    internal readonly Dictionary<EntityRefId, ItemEvalNew> ItemsNew = [];

    internal IEnumerable<ItemEvalNew> FindItemsFor(IEnumerable<ItemRoleKey> keys)
    {
        HashSet<EntityRefId> matchingItemIds = [];

        foreach (var key in keys)
        {
            if (this.ItemIdsByRole.TryGetValue(key, out var itemIds))
                matchingItemIds.UnionWith(itemIds);
        }

        List<ItemEvalNew> evaluations = new(matchingItemIds.Count);

        foreach (var itemId in matchingItemIds)
            if (this.ItemsNew.TryGetValue(itemId, out var evaluation))
                evaluations.Add(evaluation);

        return evaluations;
    }
    internal void RegisterNew(Entity item, ItemEvalNew evaluation)
    {
        this.ItemsNew.Add(item.RefId, evaluation);

        foreach (var (key, _) in evaluation.Roles)
        {
            if (!this.ItemIdsByRole.TryGetValue(key, out var itemIds))
                this.ItemIdsByRole[key] = itemIds = [];

            itemIds.Add(item.RefId);
        }
    }
    internal void Remove(EntityRefId refId)
    {
        if (!this.ItemsNew.Remove(refId, out var evaluation))
            return;

        foreach (var (key, _) in evaluation.Roles)
        {
            if (!this.ItemIdsByRole.TryGetValue(key, out var itemIds))
                continue;

            itemIds.Remove(refId);

            if (itemIds.Count == 0)
                this.ItemIdsByRole.Remove(key);
        }
    }
    internal bool TryQueryNew(Entity item, out ItemEvalNew entry)
        => this.ItemsNew.TryGetValue(item.RefId, out entry);
}

//using Project1.Core.Entities;
//using Project1.Core.Systems.ItemRoles;
//using Project1.Framework;
//using System;
//using System.Collections.Generic;
//using System.Linq;

//namespace Project1.Core.AI;

//internal sealed class Knowledge : Inspectable
//{
//    internal readonly Dictionary<EntityRefId, ItemEvalNew> ItemsNew = [];
//    readonly Dictionary<ItemRoleKey, HashSet<EntityRefId>> ItemIdsByRole = [];

//    internal IEnumerable<ItemEvalNew> FindItemsFor(IEnumerable<ItemRoleKey> keys)
//    {
//        var keySet = keys.ToHashSet();

//        return this.ItemsNew.Values
//            .Where(eval => eval.Roles.Any(role => keySet.Contains(role.Key)));
//    }

//    internal void RegisterNew(Entity item, ItemEvalNew evaluation)
//        => this.ItemsNew.Add(item.RefId, evaluation);

//    internal void Remove(EntityRefId refId)
//        => this.ItemsNew.Remove(refId);

//    internal bool TryQueryNew(Entity item, out ItemEvalNew entry)
//        => this.ItemsNew.TryGetValue(item.RefId, out entry);
//}
