using Microsoft.Xna.Framework;
using Project1.Core.AI;
using Project1.Core.AI.Behaviors;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Reservations;
using Project1.Core.Towns.Designations;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Towns.Constructions.AI;

sealed class Planner_Build : Planner
{
    protected override Plan? TryPlan(Actor actor)
    {
        var manager = actor.Map!.Town.ConstructionsManager;

        var buildablesReady = manager.GetConstructionsReady().Where(comp => actor.CanReserve(comp.Parent));
        var buildablesUnready = manager.GetConstructionsUnready().Where(comp => actor.CanReserve(comp.Parent));

        var carried = actor.Hauled;
        if (carried is not null)
        {
            var (target, cell) = GetCarriedUsefulness(actor, buildablesUnready);
            if (target is not null)
            {
                // can i collect more of what i'm carrying that is near me and is useful for the target or any other target around it?
                var extraCapacity = carried.StackAvailableSpace;// target.Missing - carried.StackSize;
                if (extraCapacity > 0)
                {
                    (Entity item, int amount) = FindMoreForNew(actor, carried, target);
                    if (item is not null)
                        return new Plan(PlanDefOf.GoHaul, new InteractionTarget(item)) { AmountA = amount }
                .AddCondition(actor, new InteractionTarget(actor.Map, cell), InteractionDefOf.Construct)
                        ;
                }
                var amountToDeposit = target.Missing;
                return new Plan(PlanDefOf.DepositConstructionMaterial, new InteractionTarget(actor.Map, cell))
                {
                    AmountA = amountToDeposit,
                    TargetB = new InteractionTarget(target.Parent),
                }
                .AddCondition(actor, new InteractionTarget(actor.Map, cell), InteractionDefOf.Construct)
                ;
                //return new Plan(PlanDefOf.GoPlace, new InteractionTarget(actor.Map, cell))
                //{
                //    Designation = DesignationDefOf.Construct,
                //    AmountA = amountToDeposit,
                //    TargetB = new InteractionTarget(target.Parent)
                //};
            }
            return null;
        }


        foreach (var comp in buildablesReady)
            foreach (var c in comp.Parent.CellsOccupied)
                if (actor.CanReach(c))
                    return new Plan(PlanDefOf.Construct, new InteractionTarget(actor.Map, c)) { /*Designation = DesignationDefOf.Construct,*/ TargetB = new InteractionTarget(comp.Parent) };

        var byRefinementAndMaterial = new Dictionary<MaterialRefinementDef, Dictionary<MaterialDef, List<BlockConstructionComp>>>();
        foreach (var b in buildablesUnready)
        {
            var r = b.Requirement.refinement;
            var m = b.Requirement.material;
            if (!byRefinementAndMaterial.TryGetValue(r, out var byMaterial))
                byRefinementAndMaterial[r] = byMaterial = [];
            if (!byMaterial.TryGetValue(m, out var list))
                byMaterial[m] = list = [];
            list.Add(b);
        }

        foreach (var (refinement, byMaterial) in byRefinementAndMaterial)
        {
            foreach (var (material, candidates) in byMaterial)
            {
                var potential = actor.Map.Hauling.GetItems(refinement, material);

                foreach (var item in potential)
                {
                    if (!actor.CanReachAndReserve(item))
                        continue;

                    foreach (var comp in candidates)
                    {
                        if (!actor.CanReserve(comp.Parent))
                            continue;

                        if (!comp.Parent.CellsOccupied.Any(c => actor.CanReach(c)))
                            continue;

                        return new Plan(PlanDefOf.GoHaul, new InteractionTarget(item))
                        {
                            AmountA = comp.Missing,
                            TargetB = new InteractionTarget(comp.Parent)
                        }
                        .AddCondition(actor, new InteractionTarget(actor.Map, comp.Cell), InteractionDefOf.Construct)
                        ;
                    }
                }
            }
        }

        //foreach (var item in actor.Map.Hauling.AllItems)
        //{
        //    if (item.Def != ItemDefOf.Ingredient)
        //        continue;
        //    var refinementDef = (MaterialRefinementDef)item.Profile;
        //    if (byRefinementAndMaterial.TryGetValue(refinementDef, out var byMaterial))
        //        if (byMaterial.TryGetValue(item.PrimaryMaterial, out var candidates))
        //            if (actor.CanReachAndReserve(item))
        //                foreach (var comp in candidates.Where(c => actor.CanReserve(c.Parent)))
        //                    if (comp.Parent.CellsOccupied.Any(c => actor.CanReach(c)))
        //                        return new Plan(PlanDefOf.GoHaul, new InteractionTarget(item)) { AmountA = comp.Missing, TargetB = new InteractionTarget(comp.Parent) };
        //}
        return null;
    }

    private static (Entity item, int amount) FindMoreForNew(Actor actor, Entity carried, BlockConstructionComp target)
    {
        if (carried.IsStackFull)
            return default;

        var allUnready = target.Map.Town.ConstructionsManager.GetConstructionsUnready();
        var totalDemand = TryCoverDemand(
            target,
            carried,
            allUnready
                .SkipWhile(c => c == target)
                .Where(c => target.Cell.GetRadial(2)
                .Contains(c.Cell)));

        var remaining = totalDemand - carried.StackSize;
        if (remaining == 0)
            return default;

        //var mapItems = target.Map.Entities;
        //foreach (var item in mapItems)
        var potential = target.Map.Hauling.GetItems(carried.Profile, carried.PrimaryMaterial);

        foreach (var item in potential)
        {
            var itemDistance = Vector3.DistanceSquared(actor.Global, item.Global);
            var constructionDistance = Vector3.DistanceSquared(actor.Global, target.Cell);

            if (itemDistance > constructionDistance) continue;
            if (!carried.CanAbsorb(item)) continue;
            var amountToTake = Math.Min(item.StackSize, Math.Min(remaining, carried.StackAvailableSpace));
            return (item, amountToTake);
        }
        return default;
    }
    private static (BlockConstructionComp target, IntVec3 cell) GetCarriedUsefulness(Actor actor, IEnumerable<BlockConstructionComp> buildings)
    {
        var item = actor.Hauled as Entity;
        foreach (var b in buildings)
        {
            if (!b.Accepts(item)) continue;
            foreach (var cell in b.Parent.CellsOccupied)
                if (actor.CanReach(cell))
                    return (b, cell);
        }
        return (null, default);
    }
    private static int TryCoverDemand(BlockConstructionComp target, Entity carried, IEnumerable<BlockConstructionComp> unready)
    {
        int totalDemand = target.Missing, maxDemand = carried.StackMax;
        foreach (var comp in unready)
        {
            totalDemand += comp.DemandFor(carried);
            if (totalDemand > maxDemand)
                return maxDemand;
        }
        return totalDemand;
    }
}