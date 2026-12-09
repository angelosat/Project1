using Project1.Core.AI;
using Project1.Core.AI.Thought;
using Project1.Core.Simulation;
using System.Diagnostics;

namespace Project1.Core.World.Combat;

internal sealed class ThoughtProcess_InCombat : ThoughtProcess
{
    internal override void TickOffMap(AIState state)
    {
        var actor = state.Owner;
        var world = (StaticWorld)actor.World;
        throw new UnreachableException();
        //var combat = world.Combat.Get(actor);
        //if (combat is null)
        //    return;

        //if (world.Actions.HasActiveAction(actor))
        //    return;

        //if (!combat.CanAct(actor))
        //    return;

        //var data = new WorldActionData_Attack { TargetId = combat.GetOther(actor).RefId };
        //WorldActionSystem.Begin(actor, data);
    }

    internal override void TickOnMap(AIState state)
    {
    }
}
