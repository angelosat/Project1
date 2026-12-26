using Project1.Core.AI.Planners;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Quests;
using Project1.Core.Towns.Services.Repairing;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors;

abstract public class Planner
{
    static readonly public List<PlannerDef> CitizenTaskGivers =
    [
        PlannerDefOf.Building,
        PlannerDefOf.Restocking,
        PlannerDefOf.Refueling,
        PlannerDefOf.Switching,
        PlannerDefOf.Chopping,
        PlannerDefOf.Foraging,
        PlannerDefOf.Digging,
        PlannerDefOf.Deconstructing,
        PlannerDefOf.Tilling,
        PlannerDefOf.Sowing,
        PlannerDefOf.Harvesting,
        PlannerDefOf.Crafting,
        PlannerDefOf.Workplace,
    ];
    static readonly public List<PlannerDef> EssentialPlanners =
    [
        PlannerDefOf.Inventory
    ];
    static readonly public Planner Idle = PlannerDefOf.Idle.Worker;
    static readonly public List<PlannerDef> UrgentPlanners = [PlannerDefOf.Eating, ConsumableDefOf.PlannerConsumables, PlannerDefOf.SmartEquip];
    static readonly public List<PlannerDef> VisitorPlanners =
    [
        PlannerDefOf.SeekHealing,
        ServiceRepairsDefOf.PlannerCustomer,
        PlannerDefOf.LodgingCheckin,
        PlannerDefOf.Buy,
        PlannerDefOf.Browse,
        QuestDefOf.PlannerQuests
    ];

    public virtual PlanDef CanGiveTask(Actor actor, InteractionTarget target) => null;
    public PlannerResult FindPlan(Actor actor)
    {
        var task = TryPlan(actor);
        task?.Actor = actor;
        return task != null ? new PlannerResult(task, this) : PlannerResult.Empty;
    }
    public Plan? FindPlanNew(Actor actor)
        => TryPlan(actor);
    public virtual bool ShouldContinue(Actor actor, Plan plan) => true;
    public virtual Plan TryTaskOn(Actor actor, InteractionTarget target, bool ignoreOtherReservations = false) => null;

    protected abstract Plan? TryPlan(Actor actor);
}
