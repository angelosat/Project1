using Project1.Core.AI;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Inventory;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Reservations;

internal sealed class ReservationManagerNew(MapBase map) : MapComponent(map)
{
    readonly Dictionary<Actor, List<ReservationNew>> ByActor = [];
    readonly Dictionary<Plan, List<ReservationNew>> ByPlan = [];
    readonly Dictionary<ReservationKey, List<ReservationNew>> ByTarget = [];
    readonly List<ReservationNew> Reservations = [];

    public void Add(ReservationNew reservation)
    {
        if (this.Reservations.Contains(reservation))
            throw new InvalidOperationException("Reservation already registered.");

        this.Reservations.Add(reservation);

        AddToIndex(this.ByTarget, reservation.Key, reservation);
        AddToIndex(this.ByActor, reservation.Actor, reservation);
        AddToIndex(this.ByPlan, reservation.Plan, reservation);
    }
    public IReadOnlyList<ReservationNew> GetAll()
        => Reservations;
    public IReadOnlyList<ReservationNew> GetByActor(Actor actor)
        => ByActor.TryGetValue(actor, out var list)
            ? list
            : [];
    public IReadOnlyList<ReservationNew> GetByPlan(Plan plan)
        => ByPlan.TryGetValue(plan, out var list)
            ? list
            : [];
    public IReadOnlyList<ReservationNew> GetByTarget(ReservationKey key)
    => ByTarget.TryGetValue(key, out var list)
        ? list
        : [];
    public void Remove(ReservationNew reservation)
    {
        if (!this.Reservations.Contains(reservation)
            || !ContainsInIndex(this.ByTarget, reservation.Key, reservation)
            || !ContainsInIndex(this.ByActor, reservation.Actor, reservation)
            || !ContainsInIndex(this.ByPlan, reservation.Plan, reservation))
        {
            throw new InvalidOperationException(
                "Reservation registry is inconsistent.");
        }

        this.Reservations.Remove(reservation);

        RemoveFromIndex(this.ByTarget, reservation.Key, reservation);
        RemoveFromIndex(this.ByActor, reservation.Actor, reservation);
        RemoveFromIndex(this.ByPlan, reservation.Plan, reservation);
    }

    static void AddToIndex<TKey>(
        Dictionary<TKey, List<ReservationNew>> index,
        TKey key,
        ReservationNew reservation)
        where TKey : notnull
    {
        if (!index.TryGetValue(key, out var list))
            index.Add(key, list = []);

        list.Add(reservation);
    }
    static bool ContainsInIndex<TKey>(
    Dictionary<TKey, List<ReservationNew>> index,
    TKey key,
    ReservationNew reservation)
    where TKey : notnull
    {
        return index.TryGetValue(key, out var list)
            && list.Contains(reservation);
    }
    static void RemoveFromIndex<TKey>(
        Dictionary<TKey, List<ReservationNew>> index,
        TKey key,
        ReservationNew reservation)
        where TKey : notnull
    {
        var list = index[key];

        if (!list.Remove(reservation))
            throw new InvalidOperationException("Reservation missing from index.");

        if (list.Count == 0)
            index.Remove(key);
    }
}
public sealed class ReservationNew(Actor actor, Plan plan, InteractionTarget target, int amount)
{
    public Actor Actor { get; } = actor;
    public int Amount { get; } = amount;
    public ReservationKey Key { get; } = new(target);
    public Plan Plan { get; } = plan;
    public InteractionTarget Target { get; } = target;
}
[EnsureStaticCtorCall]
internal static class ReservationSystem
{
    static ReservationSystem()
    {
        Registry.Register<EntityForbiddenEvent>(OnEntityForbidden);
        Registry.Register<EntityDespawnedEvent>(OnEntityDespawned);
        Registry.Register<CellsInvalidatedEvent>(OnCellInvalidated);
        Registry.Register<ActorCarriedNewItemEvent>(OnActorCarriedNewItem);
    }

    internal static bool CanReserve(Actor actor,
                                    InteractionTarget target,
                                    int amount = -1,
                                    bool ignoreOtherReservations = false)
    {
        if (target.Type == TargetType.Null)
            throw new ArgumentException("Cannot reserve a null target.");

        if (target.Type == TargetType.Entity && target.Object.Parent == actor)
            return true;

        if (target.Type == TargetType.Cell && amount > 1)
            throw new InvalidOperationException(
                "Cannot reserve more than one unit of a cell.");

        if (target.HasObject && target.Object.IsForbidden)
            return false;

        if (ignoreOtherReservations)
            return true;

        if (amount == -1)
            amount = target.HasObject ? target.Object.StackSize : 1;

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        var totalAmount = target.Type switch
        {
            TargetType.Entity => target.Object.StackSize,
            TargetType.Cell or TargetType.BlockEntity => 1,
            _ => throw new NotSupportedException(
                $"Cannot calculate reservation amount for target type {target.Type}.")
        };

        return amount <= GetUnreservedAmount(
            GetManager(actor.Map),
            new ReservationKey(target),
            totalAmount);
    }
    internal static bool CanReserve(
        Actor actor,
        Entity item,
        int amount = -1,
        bool ignoreOtherReservations = false)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (item.Parent == actor)
            return true;

        if (item.IsForbidden)
            return false;

        if (ignoreOtherReservations)
            return true;

        if (amount == -1)
            amount = item.StackSize;

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        return amount <= GetUnreservedAmount(GetManager(actor),
                                             new ReservationKey(item),
                                             item.StackSize);
    }
    internal static int GetReservedAmount(Actor actor, Entity item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var manager = GetManager(actor);
        return manager.GetByTarget(new ReservationKey(item))
            .Where(r => r.Actor == actor)
            .Sum(r => r.Amount);
    }
    //internal static int GetUnreservedAmount(InteractionTarget target)
    //{
    //    var totalAmount = target.Type switch
    //    {
    //        TargetType.Entity => target.Object.StackSize,
    //        TargetType.Cell or TargetType.BlockEntity => 1,
    //        _ => throw new NotSupportedException(
    //            $"Cannot calculate reservation amount for target type {target.Type}.")
    //    };

    //    return GetUnreservedAmount(
    //        target.Map,
    //        new ReservationKey(target),
    //        totalAmount);
    //}
    //internal static int GetUnreservedAmount(Entity entity)
    //{
    //    ArgumentNullException.ThrowIfNull(entity);

    //    return GetUnreservedAmount(
    //        entity.Map.Reservations,
    //        new ReservationKey(entity),
    //        entity.StackSize);
    //}
    internal static int GetUnreservedAmount(Actor actor, Entity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return GetUnreservedAmount(
            GetManager(actor),
            new ReservationKey(entity),
            entity.StackSize);
    }
    //internal static int GetUnreservedAmount(
    //    MapBase map,
    //    ReservationKey key,
    //    int totalAmount)
    //{
    //    return GetUnreservedAmount(map.Reservations, key, totalAmount);
    //}
    internal static bool IsReserved(Entity item)
    => GetManager(item).GetByTarget(new ReservationKey(item)).Count > 0;
    internal static bool IsReserved(MapBase map, IntVec3 global)
        => GetManager(map).GetByTarget(new ReservationKey(global)).Count > 0;
    internal static bool Reserve(Actor actor,
                                 Plan plan,
                                 InteractionTarget target,
                                 int amount = -1)
    {
        if (target.Type == TargetType.Null)
            throw new ArgumentException("Cannot reserve a null target.");

        if (target.Map is MapBase targetMap && actor.Map != targetMap)
            throw new InvalidOperationException(
                "Actor and reservation target must belong to the same map.");

        if (target.Type == TargetType.Cell)
            amount = 1;
        else if (amount == -1)
            amount = target.HasObject ? target.Object.StackSize : 1;

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        if (target.HasObject && target.Object.IsForbidden)
            return false;

        if (target.HasObject && amount > target.Object.StackSize)
            throw new InvalidOperationException(
                "Reservation quantity exceeds target stack size.");

        var key = new ReservationKey(target);
        var manager = GetManager(actor);

        var existing = manager.GetByPlan(plan)
            .FirstOrDefault(r => r.Key == key);

        if (existing != null && existing.Actor != actor)
            throw new InvalidOperationException(
                "Plan already has a reservation owned by another actor.");

        var totalAmount = target.HasObject ? target.Object.StackSize : 1;

        var available = GetUnreservedAmount(
            manager,
            key,
            totalAmount) + (existing?.Amount ?? 0);

        if (amount > available)
            return false;

        if (existing != null)
            manager.Remove(existing);

        manager.Add(new ReservationNew(actor, plan, target, amount));

        return true;
    }
    internal static void Unreserve(Plan plan)
    {
        var manager = GetManager(plan.Actor);
        foreach (var reservation in manager.GetByPlan(plan).ToList())
            manager.Remove(reservation);
    }
    internal static void Unreserve(Actor actor)
    {
        var manager = GetManager(actor);
        foreach (var reservation in manager.GetByActor(actor).ToList())
            manager.Remove(reservation);
    }
    internal static void Unreserve(InteractionTarget target)
    {
        Unreserve(GetManager(target.Map), new ReservationKey(target));
    }
    internal static void Unreserve(ReservationManagerNew manager, ReservationKey key)
    {
        foreach (var reservation in manager.GetByTarget(key).ToList())
            manager.Remove(reservation);
    }
    internal static void Unreserve(Actor actor, Plan plan)
    {
        var manager = GetManager(actor);

        foreach (var reservation in manager.GetByPlan(plan).ToList())
            manager.Remove(reservation);
    }

    static ReservationManagerNew GetManager(Entity entity) => entity.Map.Reservations;
    static ReservationManagerNew GetManager(MapBase map) => map.Reservations;
    private static int GetUnreservedAmount(
        ReservationManagerNew manager,
        ReservationKey key,
        int totalAmount)
    {
        var reservedAmount = 0;

        foreach (var reservation in manager.GetByTarget(key))
        {
            if (reservation.Amount == -1)
                return 0;

            reservedAmount += reservation.Amount;
        }

        var availableAmount = totalAmount - reservedAmount;

        if (availableAmount < 0)
            throw new InvalidOperationException(
                $"Reservations exceed the available amount for target {key}.");

        return availableAmount;
    }
    static void Invalidate(ReservationManagerNew manager, ReservationKey key)
    {
        var reservations = manager.GetByTarget(key).ToList();

        foreach (var reservation in reservations)
            manager.Remove(reservation);

        foreach (var plan in reservations.Select(r => r.Plan).Distinct())
            plan.Cancel();
    }
    private static void OnActorCarriedNewItem(ActorCarriedNewItemEvent e)
    {
        var manager = e.Actor.Map.Reservations;
        var key = new ReservationKey(e.Source);

        foreach (var reservation in manager.GetByTarget(key).ToList())
        {
            if (reservation.Actor == e.Actor)
                manager.Remove(reservation);
        }
    }
    private static void OnCellInvalidated(CellsInvalidatedEvent e)
    {
        foreach (var cell in e.Positions)
            Invalidate(e.Map.Reservations, new ReservationKey(cell));
    }
    private static void OnEntityDespawned(EntityDespawnedEvent e)
    {
        Invalidate(e.Entity.Map.Reservations, new ReservationKey(e.Entity));
    }
    private static void OnEntityForbidden(EntityForbiddenEvent e)
    {
        Invalidate(e.Entity.Map.Reservations, new ReservationKey(e.Entity));
    }

    
   
}

public static class ReservationExtensions
{
    extension(Actor actor)
    {
        public bool CanReserve(BlockEntity target)
            => ReservationSystem.CanReserve(actor, new InteractionTarget(target), 1, false);
        public bool CanReserve(IntVec3 target)
            => ReservationSystem.CanReserve(actor, new InteractionTarget(actor.Map, target), 1, false);
        public bool CanReserve(InteractionTarget target, int stackcount = -1, bool force = false)
            => ReservationSystem.CanReserve(actor, target, stackcount, force);
        public bool CanReserve(Entity target, int stackcount = -1, bool force = false)
            => ReservationSystem.CanReserve(actor, target, stackcount, force);
    }
    extension(Entity item)
    {
        public bool IsReserved => ReservationSystem.IsReserved(item);
    }
}

public readonly record struct ReservationKey(
    TargetType Type,
    EntityRefId EntityID,
    IntVec3 Global)
{
    public ReservationKey(InteractionTarget target)
        : this(target.Type, target.EntityID, target.Global)
    {
    }
    public ReservationKey(Entity entity)
        : this(TargetType.Entity, entity.RefId, entity.Global)
    {
    }
    public ReservationKey(IntVec3 global)
        : this(TargetType.Cell, EntityRefId.Null, global)
    {
    }
}