using Project1.Core.Entities;
using Project1.Core.Systems.ItemRoles;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.AI;

internal sealed class Knowledge : Inspectable
{
    internal readonly Dictionary<EntityRefId, ItemEvalNew> ItemsNew = [];

    internal IEnumerable<ItemEvalNew> FindItemsFor(IEnumerable<ItemRoleKey> keys)
    //=> this.ItemsNew.Values.Where(eval => keys.Intersect(eval.Roles.Select(r => r.Key)).Any());
    //=> this.ItemsNew.Values.Where(eval => eval.Roles.Select(r => r.Key).Intersect(keys).Any());
    {
        var evaluations = this.ItemsNew.Values.ToList();
        var byrole = evaluations.Where(eval => eval.Roles.Any(role=>keys.Contains(role.Key)));
        return byrole;
    }

    internal void RegisterNew(Entity item, ItemEvalNew evaluation)
        => this.ItemsNew.Add(item.RefId, evaluation);

    internal void Remove(EntityRefId refId)
        => this.ItemsNew.Remove(refId);

    internal bool TryQueryNew(Entity item, out ItemEvalNew entry)
        => this.ItemsNew.TryGetValue(item.RefId, out entry);
}
