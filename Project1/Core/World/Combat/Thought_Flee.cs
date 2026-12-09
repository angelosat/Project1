using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Thoughts;
using System.Linq;

namespace Project1.Core.World.Combat;

sealed class Thought_Flee : ThoughtSource<WorldCombatFleeEvent>
{
    internal override void Handle(WorldCombatFleeEvent e)
    {
        //foreach(var actor in WorldActionSystem.WhereTarget(e.Actor))
        //foreach(var actor in EncounterSystem.GetCurrentEnemiesOf(e.Actor))
        foreach (var actor in e.AffectedEnemyIds.Select(e.World.Resolve<Actor>))
            actor.Log.Write(e.Success ? $"My enemy has fled" : $"My enemy attempted to flee but was unsuccessful");
        e.Actor.Log.Write(e.Success ? $"I have successfully fled" : $"My flee attempt was unsuccessful");
    }
}
