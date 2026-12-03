using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

internal abstract class ItemRoleWorker
{
    public ItemRoleWorker() { }
    internal abstract ItemRoleKey CreateKey(IDataReader r);
    abstract public int GetInventoryScore(Actor actor, Entity item);
    abstract public int GetSituationalScore(Actor actor, Entity item);
    abstract internal float GetSituationalScore(Actor actor, ItemRoleKey key, Entity item);

    abstract internal IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item);
}

internal abstract class ItemRoleWorker<T> : ItemRoleWorker where T : ItemRoleKey
{
    abstract protected float GetSituationalScore(Actor actor, T key, Entity item);
    internal sealed override float GetSituationalScore(Actor actor, ItemRoleKey key, Entity item)
        => this.GetSituationalScore(actor, (T)key, item);
}
