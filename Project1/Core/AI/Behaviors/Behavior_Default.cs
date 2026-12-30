using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.AI.Behaviors.Pathing;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors;

sealed class Behavior_Default : BehaviorExecutePlan
{
    public override string Name { get; } = "Default";

    protected override IEnumerable<Behavior> GetSteps()
    {
        yield return new BehaviorResolvePath(this.Actor.CurrentPlan.Def.Interaction.Range);
        yield return new BehaviorResolveInteraction();
    }
    protected override bool ReserveExtra()
    {
        return this.ReserveAll();
    }
}
