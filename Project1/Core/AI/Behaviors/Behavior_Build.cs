using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.AI.Behaviors.Pathing;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors;

sealed class Behavior_Build : BehaviorExecutePlan
{
    public override string Name { get; } = "Finishing Construction";

    protected override IEnumerable<Behavior> GetSteps()
    {
        yield return new BehaviorResolvePath(this.Actor.CurrentPlan.Def.Interaction.Range);
        yield return new BehaviorResolveInteraction();
        //this.FailOnNoConstructionDesignation();
        //yield return new BehaviorResolvePath(PathEndMode.Touching)
        //    .FailOnInvalidInteraction(this.Actor, this.Plan);
        //yield return new BehaviorResolveInteraction();
    }
    //protected override IEnumerable<string> Errors()
    //{
    //    foreach(var error in base.Errors())
    //        yield return error;

    //    if (!this.Actor.Map.Town.ConstructionsManager.IsDesignatedConstruction(this.Plan.TargetA.Global))
    //        yield return $"{this.Plan.TargetA} is not a construction (BEHAVIOR)";
    //}
    protected override bool ReserveExtra()
    {
        return this.ReserveAll();
    }
}
