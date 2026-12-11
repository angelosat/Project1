using Project1.Core.Systems.Encounters;
using Project1.Core.Systems.Thoughts;
using System.Linq;

namespace Project1.Core.World.Combat;

sealed class Thought_CombatFinish : ThoughtSource<CombatFinishedEvent>
{
    internal override void Handle(CombatFinishedEvent e)
    {
        foreach (var actor in e.Winners)
            actor.AI.State.Log.Write($"I defeated {string.Join(", ", e.Loosers.Select(l => l.Name))}");
        foreach (var actor in e.Loosers)
            actor.AI.State.Log.Write($"I was defeated by {string.Join(", ", e.Winners.Select(l => l.Name))}");
    }
}
