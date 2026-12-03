using Project1.Core.Entities;
using Project1.Core.Systems.ItemRoles;
using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.AI;

internal sealed class Knowledge : Inspectable
{
    internal readonly Dictionary<EntityRefId, ItemEvalNew> ItemsNew = [];

    internal void RegisterNew(Entity item, ItemEvalNew evaluation)
    => this.ItemsNew.Add(item.RefId, evaluation);
 
    internal bool TryQueryNew(Entity item, out ItemEvalNew entry)
    => this.ItemsNew.TryGetValue(item.RefId, out entry);
}
