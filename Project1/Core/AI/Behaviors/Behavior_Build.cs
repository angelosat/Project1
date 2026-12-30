using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Entities.Actors;
using Project1.Framework;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.AI.Behaviors;

sealed class Behavior_Dig : Behavior_Default
{
    public override string Name { get; } = "Digging";
    protected override IEnumerable<string> ErrorsInt()
    {
        var actor = this.Actor;
        var target = this.Plan.TargetA;
        var cell = target.Global.ToCell();
        var map = actor.Map!;
        if (map.GetEntitiesAt(cell).Any(e => e is Actor))
            yield return $"cell above {cell} is occupied";
    }
}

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
    //protected override IEnumerable<string> ErrorsInt()
    //{
    //    //foreach(var error in base.Errors())
    //    //    yield return error;

    //    if (!this.Actor.Map.Town.ConstructionsManager.IsDesignatedConstruction(this.Plan.TargetA.Global))
    //        yield return $"{this.Plan.TargetA} is not a construction (BEHAVIOR)";
    //}
    protected override bool ReserveExtra()
    {
        return this.ReserveAll();
    }
}


//public abstract class InteractionCondition
//{
//    public abstract string? Evaluate(InteractionContext ctx);
//}
//public abstract class InteractionCondition<T> : InteractionCondition where T : InteractionContext
//{
//    public sealed override string? Evaluate(InteractionContext ctx)
//        => this.Evaluate((T)ctx);
//    protected abstract string? Evaluate(T ctx);
//}
//public sealed class Condition_Build : InteractionCondition<Interaction_Build.Context>
//{
//    protected override string? Evaluate(Interaction_Build.Context ctx)
//    {
//        throw new System.NotImplementedException();
//    }
//}
