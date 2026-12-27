using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Ownership;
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
        //Registry.Register<ActorCarriedItemEvent>(OnActorCarriedItem);
        Registry.Register<SlotUpdatedNewEvent>(OnSlotUpdated);
        Registry.WorldEventHooksServer.Register<EntityRegisteredNewEvent>(OnEntityRegistered);
        Registry.WorldEventHooksServer.Register<EntitySpawnedNewEvent>(OnEntitySpawned);
        Registry.WorldEventHooksServer.Register<WorldLoadedEvent>(OnWorldLoaded);
        Registry.Register<ItemClaimedEvent>(OnItemClaimed);
    }

    private static void OnItemClaimed(ItemClaimedEvent e)
    {
        var item = e.Item;
        var actor = e.NewOwner;

        foreach (var otherActor in actor.World.Entities.OfType<Actor>())
        {
            if (otherActor == actor)
                continue;

            var prefs = otherActor.AI.State.ItemPreferences;
            var knowledge = otherActor.AI.State.Knowledge;

            prefs.RemoveFromWishlist(item.RefId, out var deletedKeys);
            knowledge.Remove(item.RefId);

            if (deletedKeys.Count == 0)
                continue;

            var replacements = knowledge.FindItemsFor(deletedKeys);

            foreach (var eval in replacements)
                prefs.TryWishlistIfBetter(eval);
        }
    }

    private static void OnSlotUpdated(SlotUpdatedNewEvent e)
    {
        //var owner = e.World.Resolve(e.Owner);
        //var slot = owner.GetSlot(e.SlotIndex);
        var slot = e.Slot;

        if (slot.Owner is not Actor actor)
            return;

        if (slot.Object is not Entity item)
            return;

        if (actor.Owns(item))
            return;

        if (!actor.AI.State.ItemPreferences.MatchesWishlist(item))
            return;

        OwnershipSystem.Claim(actor, item);

        //foreach (var otherActor in actor.World.Entities.OfType<Actor>())
        //{
        //    if (otherActor == actor)
        //        continue;

        //    var prefs = otherActor.AI.State.ItemPreferences;
        //    var knowledge = otherActor.AI.State.Knowledge;

        //    prefs.RemoveFromWishlist(item.RefId, out var deletedKeys);
        //    knowledge.Remove(item.RefId);

        //    if (deletedKeys.Count == 0)
        //        continue;

        //    var replacements = knowledge.FindItemsFor(deletedKeys);

        //    foreach (var eval in replacements)
        //        prefs.TryWishlistIfBetter(eval);
        //}
    }

    private static void OnActorCarriedItem(ActorCarriedItemEvent e)
    {
        if (e.World.Resolve(e.ActorId) is not Actor actor)
            return;
        var item = actor.Hauled;
        if (item.RefId != e.ItemId)
            throw new InvalidOperationException();
        var manager = actor.AI.State.ItemPreferences;
        if(manager.MatchesWishlist(item))
            OwnershipSystem.Claim(actor, item);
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
        //var entity = e.World.Resolve(e.EntityId);
        var entity = e.Entity;
        var map = entity.Map;
        if (entity is Actor actor)
        {
            var manager = actor.AI.State.ItemEvaluation;
            foreach (var i in map.Entities)
                manager.TryEnqueue(i);
        }
        else
        {
            var actors = map.Entities.OfType<Actor>();
            foreach(var a in actors)
            {
                var manager = a.AI.State.ItemEvaluation;
                manager.TryEnqueue(entity);
            }
        }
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
