using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

internal abstract class ItemRoleWorker
{
    public ItemRoleWorker() { }

    internal abstract ItemRoleKey CreateKey(IDataReader r);

    //abstract internal float GetSituationalScore(Actor actor, ItemRoleKey key, Entity item);

    //abstract internal float GetSituationalEquipScore(Actor actor, ItemRoleKey key, Entity item);

    virtual internal float GetSituationalScore(Actor actor, ItemRoleKey key, Entity item) => 0f;

    virtual internal float GetSituationalEquipScore(Actor actor, ItemRoleKey key, Entity item) => 0f;

    abstract internal IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item);
}

internal abstract class ItemRoleWorker<T> : ItemRoleWorker where T : ItemRoleKey
{
    virtual protected float GetSituationalScore(Actor actor, T key, Entity item) => 0f;
    internal sealed override float GetSituationalScore(Actor actor, ItemRoleKey key, Entity item)
        => this.GetSituationalScore(actor, (T)key, item);
    virtual protected float GetSituationalEquipScore(Actor actor, T key, Entity item) => 0f;
    internal sealed override float GetSituationalEquipScore(Actor actor, ItemRoleKey key, Entity item)
        => this.GetSituationalEquipScore(actor, (T)key, item);
}
