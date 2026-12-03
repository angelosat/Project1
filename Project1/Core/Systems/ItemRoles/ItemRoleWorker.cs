using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

public abstract class ItemRoleWorker
{
    public ItemRoleWorker() { }
    internal abstract ItemRoleKey CreateKey(IDataReader r);
    abstract public int GetInventoryScore(Actor actor, Entity item);
    abstract public int GetSituationalScore(Actor actor, Entity item);

    abstract internal IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item);
}
