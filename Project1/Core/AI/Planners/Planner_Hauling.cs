using Project1.Core.AI.Behaviors;
using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Ownership;
using Project1.Core.Systems.Reservations;
using Project1.Framework;
using System;
using System.Diagnostics;
using System.Linq;

namespace Project1.Core.AI.Planners;

sealed class Planner_Hauling : Planner
{
    protected override Plan? TryPlan(Actor actor)
    {
        var stopwatch = Stopwatch.StartNew();
        var carried = actor.Hauled;
        var map = actor.Map;
        var town = map.Town;
        var stockpiles = map.Hauling.AllTargets.OrderByDescending(i => i.Priority);//  map.Town.ZoneManager.GetZones<Stockpile>().OrderByDescending(i => i.Priority);

        var stopwatchh = Stopwatch.StartNew();

        var mapItems = map.Haulables
            .Union(map.Hauling.InventoryItems)
            .Where(actor.CanReachAndReserve)
            .Where(i => !i.IsOwned && !town.IsClaimedBySystem(i));

        var candidates = mapItems.ToList();

        stopwatchh.Stop();
        Debug.WriteLine($"Hauling candidate filtering: {stopwatchh.Elapsed.TotalMilliseconds:F3} ms | Candidates: {candidates.Count}");
        //var mapItems = map.Haulables
        //    .Union(map.Hauling.InventoryItems)
        //    .Where(actor.CanReachAndReserve)
        //    .Where(i => !i.IsOwned && !town.IsClaimedBySystem(i));


        //.SortByReachableRegionDistance(actor);
        //.ToList();

        // if actor is currently carrying something and doesn't own it
        if (carried is not null)
        {
            if (actor.Owns(carried))
                return null;
            // if stack = stackmax
            if (carried.IsStackFull)
            {
                // iterate stockpiles by priority 
                foreach (var stockpile in stockpiles)
                {
                    ////until the first one that accepts it - intvec3? or targetargs place = stockpile.findplacefor(item)
                    //var place = stockpile.FindPlaceFor(carried);

                    //if (place is not null)
                    //    // emit godeliver task at place
                    //    return new Plan(PlanDefOf.HaulToStockpile, place);

                    //until the first one that accepts it - intvec3? or targetargs place = stockpile.findplacefor(item)
                    var places = stockpile.GetCandidateCells(carried).Where(actor.CanReachAndReserve);
                    foreach (var cell in places)
                    {
                        // emit godeliver task at place
                        var plan = new Plan(PlanDefOf.HaulToStockpile, new InteractionTarget(actor.Map, cell)) { Continuation = PlanContinuationPolicy.Yield };
                        stopwatch.Stop();
                        $"{plan} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
                        return plan;
                        //return new Plan(PlanDefOf.HaulToStockpile, new InteractionTarget(actor.Map, cell)) { Continuation = PlanContinuationPolicy.Yield };
                    }
                }
            }
            // else if can carry more
            else
            {
                // start iterating stockpiles until
                foreach (var stockpile in stockpiles)
                {
                    int availableCapacity = stockpile.GetAvailableSpaceFor(carried);
                    var diff = availableCapacity - carried.StackSize;
                    if (diff > 0)
                    {
                        // then iterate map items 
                        foreach (var item in candidates)
                        {
                            var currentStockpile = stockpiles.FirstOrDefault(s => s.Contains(item));
                            if (currentStockpile != null && currentStockpile.Accepts(item))
                                continue; // skip items already properly stored
                            //until a valid one is found and emit gohaul with target amount math.min(diff, target.stacksize)
                            if (carried.CanAbsorb(item))
                            {
                                var plann = new Plan(PlanDefOf.GoHaul, item) { AmountA = Math.Min(diff, item.StackSize) };
                                stopwatch.Stop();
                                $"{plann} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
                                return plann;
                            }
                        }
                        var places = stockpile.GetCandidateCells(carried).Where(actor.CanReachAndReserve);
                        foreach (var cell in places)
                        {
                            // emit godeliver task at place
                            var plann = new Plan(PlanDefOf.HaulToStockpile, new InteractionTarget(actor.Map, cell)) { Continuation = PlanContinuationPolicy.Yield };
                            stopwatch.Stop();
                            $"{plann} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
                            return plann;
                        }
                    }
                }
            }
            // carried item is useless so place it in current cell (or throw/let it drop)
            // TODO: return null and let a final cleanup planner drop it at feet or at nearest empty cell
            // this is the final cleanup planner??
            var freeCells = actor.Map.FindNearestEmptyCellsOrCurrent(actor.Cell.Below, 3);
            var finalCell = freeCells.FirstOrDefault();
            //return new Plan(PlanDefOf.GoPlace, new TargetArgs(actor.Map, actor.Cell));
            var plannnn = new Plan(PlanDefOf.GoPlace, new InteractionTarget(actor.Map, finalCell));
            stopwatch.Stop();
            $"{plannnn} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
            return plannnn;
        }
        // if actor has empty hands
        // iterate map items
        Entity? bestItem = null;
        int bestDistance = int.MaxValue;
        int bestCapacity = 0;

        foreach (var item in candidates)
        {
            var lookupStopwatch = Stopwatch.StartNew();

            var currentStockpile = stockpiles.FirstOrDefault(s => s.Contains(item));

            lookupStopwatch.Stop();
            Debug.WriteLine($"Stockpile lookup: {lookupStopwatch.Elapsed.TotalMilliseconds:F3} ms");

            var capacityStopwatch = Stopwatch.StartNew();

            var availableCapacity = 0;

            foreach (var stockpile in stockpiles)
            {
                if (stockpile == currentStockpile)
                    continue;

                var capacity = stockpile.GetAvailableSpaceFor(item);
                if (capacity == 0)
                    continue;

                if (currentStockpile is null ||
                    !currentStockpile.Accepts(item) ||
                    stockpile.Priority > currentStockpile.Priority)
                {
                    availableCapacity = capacity;
                    break;
                }
            }

            capacityStopwatch.Stop();
            Debug.WriteLine($"Stockpile capacity checks: {capacityStopwatch.Elapsed.TotalMilliseconds:F3} ms");
            //var currentStockpile = stockpiles.FirstOrDefault(s => s.Contains(item));

            //var availableCapacity = 0;

            //foreach (var stockpile in stockpiles)
            //{
            //    if (stockpile == currentStockpile)
            //        continue;

            //    var capacity = stockpile.GetAvailableSpaceFor(item);
            //    if (capacity == 0)
            //        continue;

            //    if (currentStockpile is null ||
            //        !currentStockpile.Accepts(item) ||
            //        stockpile.Priority > currentStockpile.Priority)
            //    {
            //        availableCapacity = capacity;
            //        break;
            //    }
            //}

            if (availableCapacity == 0)
                continue;

            var distance = map.GetRegionDistance(
                actor.GetCellStandingOn(),
                item.Global.ToCell(),
                actor);

            if (distance < 0 || distance >= bestDistance)
                continue;

            bestItem = item;
            bestDistance = distance;
            bestCapacity = availableCapacity;
        }

        if (bestItem is not null)
        {
            var unreservedAmount = ReservationSystem.GetUnreservedAmount(actor, bestItem);
            stopwatch.Stop();
            var plannnn = new Plan(PlanDefOf.GoHaul, bestItem)
            {
                AmountA = Math.Min(unreservedAmount, bestCapacity)
            };
            $"{plannnn} returned in {stopwatch.Elapsed.TotalMilliseconds} ms".ToConsole();
            return plannnn;
        }

        return null;
    }
}


//using Project1.Core.AI.Behaviors;
//using Project1.Core.AI.Behaviors.Pathing;
//using Project1.Core.Entities.Actors;
//using Project1.Core.Systems.Inventory;
//using Project1.Core.Systems.Ownership;
//using Project1.Core.Systems.Reservations;
//using Project1.Framework;
//using System;
//using System.Diagnostics;
//using System.Linq;

//namespace Project1.Core.AI.Planners;

//sealed class Planner_Hauling : Planner
//{
//    protected override Plan? TryPlan(Actor actor)
//    {
//        var stopwatch = Stopwatch.StartNew();
//        var carried = actor.Hauled;
//        var map = actor.Map;
//        var town = map.Town;
//        var stockpiles = map.Hauling.AllTargets.OrderByDescending(i => i.Priority);//  map.Town.ZoneManager.GetZones<Stockpile>().OrderByDescending(i => i.Priority);
//        var mapItems = map.Haulables
//            .Union(map.Hauling.InventoryItems)
//            .Where(actor.CanReachAndReserve)
//            .Where(i => !i.IsOwned && !town.IsClaimedBySystem(i));
//            //.SortByReachableRegionDistance(actor);
//            //.ToList();

//        // if actor is currently carrying something and doesn't own it
//        if (carried is not null)
//        {
//            if (actor.Owns(carried))
//                return null;
//            // if stack = stackmax
//            if (carried.IsStackFull)
//            {
//                // iterate stockpiles by priority 
//                foreach (var stockpile in stockpiles)
//                {
//                    ////until the first one that accepts it - intvec3? or targetargs place = stockpile.findplacefor(item)
//                    //var place = stockpile.FindPlaceFor(carried);

//                    //if (place is not null)
//                    //    // emit godeliver task at place
//                    //    return new Plan(PlanDefOf.HaulToStockpile, place);

//                    //until the first one that accepts it - intvec3? or targetargs place = stockpile.findplacefor(item)
//                    var places = stockpile.GetCandidateCells(carried).Where(actor.CanReachAndReserve);
//                    foreach (var cell in places)
//                    {
//                        // emit godeliver task at place
//                        var plan = new Plan(PlanDefOf.HaulToStockpile, new InteractionTarget(actor.Map, cell)) { Continuation = PlanContinuationPolicy.Yield };
//                        stopwatch.Stop();
//                        $"{plan} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
//                        return plan;
//                        //return new Plan(PlanDefOf.HaulToStockpile, new InteractionTarget(actor.Map, cell)) { Continuation = PlanContinuationPolicy.Yield };
//                    }
//                }
//            }
//            // else if can carry more
//            else
//            {
//                // start iterating stockpiles until
//                foreach (var stockpile in stockpiles)
//                {
//                    int availableCapacity = stockpile.GetAvailableSpaceFor(carried);
//                    var diff = availableCapacity - carried.StackSize;
//                    if (diff > 0)
//                    {
//                        // then iterate map items 
//                        foreach (var item in mapItems)
//                        {
//                            var currentStockpile = stockpiles.FirstOrDefault(s => s.Contains(item));
//                            if (currentStockpile != null && currentStockpile.Accepts(item))
//                                continue; // skip items already properly stored
//                            //until a valid one is found and emit gohaul with target amount math.min(diff, target.stacksize)
//                            if (carried.CanAbsorb(item))
//                            {
//                                var plann = new Plan(PlanDefOf.GoHaul, item) { AmountA = Math.Min(diff, item.StackSize) };
//                                stopwatch.Stop();
//                                $"{plann} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
//                                return plann;
//                            }
//                        }
//                        var places = stockpile.GetCandidateCells(carried).Where(actor.CanReachAndReserve);
//                        foreach (var cell in places)
//                        {
//                            // emit godeliver task at place
//                            var plann = new Plan(PlanDefOf.HaulToStockpile, new InteractionTarget(actor.Map, cell)) { Continuation = PlanContinuationPolicy.Yield };
//                            stopwatch.Stop();
//                            $"{plann} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
//                            return plann;
//                        }
//                    }
//                }
//            }
//            // carried item is useless so place it in current cell (or throw/let it drop)
//            // TODO: return null and let a final cleanup planner drop it at feet or at nearest empty cell
//            // this is the final cleanup planner??
//            var freeCells = actor.Map.FindNearestEmptyCellsOrCurrent(actor.Cell.Below, 3);
//            var finalCell = freeCells.FirstOrDefault();
//            //return new Plan(PlanDefOf.GoPlace, new TargetArgs(actor.Map, actor.Cell));
//            var plannnn = new Plan(PlanDefOf.GoPlace, new InteractionTarget(actor.Map, finalCell));
//            stopwatch.Stop();
//            $"{plannnn} returned in {stopwatch.ElapsedMilliseconds} ms".ToConsole();
//            return plannnn;
//        }
//        // if actor has empty hands
//        // iterate map items
//        foreach (var item in mapItems)
//        {
//            var currentStockpile = stockpiles.FirstOrDefault(s => s.Contains(item));
//            // iterate map stockpiles sorted by priority
//            foreach (var stockpile in stockpiles)
//            {
//                if (stockpile == currentStockpile)
//                    continue;

//                int availableCapacity = stockpile.GetAvailableSpaceFor(item);
//                if (availableCapacity == 0)
//                    continue;
//                // TODO only consider unreserved quantity of the stack

//                if (currentStockpile is null ||
//                    !currentStockpile.Accepts(item) ||
//                    stockpile.Priority > currentStockpile.Priority)
//                {
//                    var unreservedAmount = ReservationSystem.GetUnreservedAmount(actor, item);
//                    var plan = new Plan(PlanDefOf.GoHaul, item) { AmountA = Math.Min(unreservedAmount, availableCapacity) };
//                    stopwatch.Stop();
//                    $"{plan} returned in {stopwatch.Elapsed.TotalMilliseconds} ms".ToConsole();
//                    return plan;
//                }
//            }
//        }

//        return null;
//    }
//}
