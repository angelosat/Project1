using Project1.Core.Simulation;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Combat;

namespace Project1.Core.Systems.Thoughts;

internal sealed class Thought_Incapacitated : ThoughtSource<ActorIncapacitatedEvent>
{
    internal override void Handle(ActorIncapacitatedEvent e)
    {
        //var world = (StaticWorld)e.Actor.World;
        //if (world.Combat.Get(e.Actor) is CombatRuntime combat)
        //{
        //    var other = combat.GetOther(e.Actor);
        //    other.Log.Write($"I have defeated {e.Actor}");
        //}
        e.Actor.AI.State.Log.Write($"I was incapacitated");
    }
}
