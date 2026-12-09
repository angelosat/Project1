using Project1.Core.Systems.Encounters;
using Project1.Core.Systems.Thoughts;

namespace Project1.Core.World.Combat;

sealed class Thought_CombatEnd : ThoughtSource<EncounterSetCombatEvent>
{
    internal override void Handle(EncounterSetCombatEvent e)
    {
        //if (e.Value)
        //    return;
        foreach (var actor in EncounterSystem.GetActors(e.World, e.EncounterId))
        {
            actor.AI.State.Log.Write(e.Value ? $"My combat started" : $"My combat finished");
        }
    }
}
