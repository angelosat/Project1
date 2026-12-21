using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Inventory;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;

[EnsureStaticCtorCall]
public static class ItemRoleSystem
{
    static ItemRoleSystem()
    {
        Registry.WorldRegister<ItemPrefsDeltaEventNew>(OnItemPrefsDelta);
        Registry.Register<InventoryItemAddedNewEvent>(OnInventoryItemAdded);
        Registry.Register<EntityDisposedNewEvent>(OnEntityDisposed);
        Registry.WorldEventHooksServer.Register<EntityRegisteredNewEvent>(OnEntityRegistered);
        Registry.WorldEventHooksServer.Register<EntitySpawnedNewEvent>(OnEntitySpawned);
        Registry.WorldEventHooksServer.Register<WorldLoadedEvent>(OnWorldLoaded);
    }

    private static void OnWorldLoaded(WorldLoadedEvent e)
    {
        foreach(var actor in e.World.GetEntities<Actor>())
            TryCommitInventory(actor);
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

    private static void OnEntityRegistered(EntityRegisteredNewEvent e)
    {
        // Immediately scan and commit inventory
        var entity = e.World.Resolve(e.EntityId);
        if (entity is not Actor actor)
            return;
        TryCommitInventory(actor);
    }

    private static void TryCommitInventory(Actor actor)
    {
        var items = actor.Inventory.GetItems().Concat(actor.Gear.GetItems());
        var manager = actor.AI.State.ItemPreferences;
        foreach (var item in items)
            manager.TryCommitNew(item);
    }

    private static void OnEntitySpawned(EntitySpawnedNewEvent e)
    {
        if (e.World.Resolve(e.EntityId) is not Actor actor)
            return;
        var manager = actor.AI.State.ItemEvaluation;
        var map = actor.Map;
        foreach (var i in map.Entities)
            manager.TryEnqueue(i);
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

    static ItemRoleDef[] ItemRoles => field ??= [.. Def.Get<ItemRoleDef>()];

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

    //static void Evaluate(Actor actor, Entity item)
    //{
    //    var preferences = actor.AI.State.ItemPreferences;

    //    if (item.Map is null) // item has despawned since being enqueued for evaluation
    //        return;
    //    if (item.OwnerId != EntityRefId.Null)
    //        return;
    //    if (item.IsForSale)
    //        return;
    //    var result = ItemRoleSystem.GetOrEvaluateAndRegisterNew(actor, item);
    //    if (actor.Map.Town.IsClaimedBySystem(item))
    //        return;
    //    //preferences.TryPreCommitNew(item, result);
    //    preferences.TryAddToWishlist(item, result);
    //}

    extension(Actor actor)
    {
        internal ItemPreferenceManager ItemPrefs => actor.AI.State.ItemPreferences;
    }
}
