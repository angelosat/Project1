using Project1.Core.Entities;
using Project1.Core.Systems.ItemRoles;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.AI;

internal sealed class Knowledge : Inspectable
{
    internal readonly Dictionary<EntityRefId, ItemEvaluation> Items = [];
    internal readonly Dictionary<EntityRefId, ItemEvalNew> ItemsNew = [];

    [Obsolete]
    internal void Register(Entity item, ItemEvaluation evaluation)
        => this.Items.Add(item.RefId, evaluation);

    internal void RegisterNew(Entity item, ItemEvalNew evaluation)
    => this.ItemsNew.Add(item.RefId, evaluation);
    //{
    //    if (item.HasOwner && item.OwnerId != this.Actor.RefId)
    //        throw new InvalidOperationException("shouldn't be evaluating to register an item owned by another actor");
    //    this.Items.Add(item.RefId, evaluation);
    //}
    internal ItemEvaluation Query(Entity item)
        => this.Items.TryGetValue(item.RefId, out var entry) ? entry : default;

    [Obsolete]
    internal bool TryQuery(Entity item, out ItemEvaluation entry)
        => this.Items.TryGetValue(item.RefId, out entry);

    internal bool TryQueryNew(Entity item, out ItemEvalNew entry)
    => this.ItemsNew.TryGetValue(item.RefId, out entry);
}
