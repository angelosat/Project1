using Project1.Core.AI;
using Project1.Core.AI.Behaviors;
using Project1.Core.AI.Behaviors.Helpers;
using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Entities.Actors;
using System.Collections.Generic;

namespace Project1.Core.Towns;

sealed class TaskBehaviorTavernWorkerTakeOrder : BehaviorExecutePlan
{
    protected override IEnumerable<Behavior> GetSteps()
    {
        var actor = this.Actor;
        var task = this.Plan;
        var customerIndex = TargetIndex.A;
        var customer = (Actor)task.GetTarget(customerIndex).Object;
        var shop = actor.Workplace as Tavern;
        var customerProps = shop.GetCustomer(customer) as CustomerTavern;

        // TODO wait until customer is seated
        yield return new BehaviorWait(() => customerProps.IsSeated);
        yield return BehaviorHelper.MoveTo(customerIndex);
        yield return new BehaviorCustom() { InitAction = () => customerProps.OrderTakenBy = actor };
    }
}
