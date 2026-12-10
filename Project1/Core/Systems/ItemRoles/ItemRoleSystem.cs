using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

[EnsureStaticCtorCall]
public static class ItemRoleSystem
{
    static ItemRoleSystem()
    {
        Registry.WorldRegister<ItemPrefsDeltaEventNew>(OnItemPrefsDelta);
        Registry.Register<InventoryItemAddedNewEvent>(OnInventoryItemAdded);
        Registry.Register<EntityDisposedNewEvent>(OnEntityDisposed);
    }

    static ItemEvalNew EvaluateNew(Actor actor, Entity item)
    {
        var results = new List<(ItemRoleKey Role, float Score)>();

        foreach (var role in ItemRoles)
        {
            var scores = role.Worker.GetRoleScores(actor, item);
            foreach (var (key, score) in scores)
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(score);
                ArgumentNullException.ThrowIfNull(key);
                results.Add((key, score));
            }
        }

        return new ItemEvalNew(item.RefId, [.. results]);
    }

    private static void OnEntityDisposed(EntityDisposedNewEvent e)
    {
        foreach (var actor in e.World.GetEntities<Actor>())
            actor.ItemPrefs.ClearItem(e.EntityId);
    }

    private static void OnInventoryItemAdded(InventoryItemAddedNewEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var item = e.World.Resolve(e.ItemId);
        actor.ItemPrefs.TryCommitNew(item);
    }

    private static void OnItemPrefsDelta(ItemPrefsDeltaEventNew e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var manager = actor.AI.State.ItemPreferences;
        foreach (var (key, newItem, score) in e.Deltas)
            manager.CommitNew(key, newItem, score);
    }

    private static ItemRoleDef[] ItemRoles => field ??= [.. Def.Get<ItemRoleDef>()];

    internal static ItemEvalNew GetOrEvaluateAndRegisterNew(Actor actor, Entity item)
    {
        var knowledge = actor.AI.State.Knowledge;

        if (knowledge.TryQueryNew(item, out var evaluation))
            return evaluation;

        evaluation = EvaluateNew(actor, item);
        knowledge.RegisterNew(item, evaluation);

        return evaluation;
    }

    internal static ItemEvalNew GetOrEvaluateNew(Actor actor, Entity item)
    {
        var knowledge = actor.AI.State.Knowledge;

        if (knowledge.TryQueryNew(item, out var evaluation))
            return evaluation;

        return EvaluateNew(actor, item);
    }

    extension(Actor actor)
    {
        internal ItemPreferenceManager ItemPrefs => actor.AI.State.ItemPreferences;
    }
}
