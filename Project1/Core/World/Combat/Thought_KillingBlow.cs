using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Thoughts;

namespace Project1.Core.World.Combat;

sealed class Thought_KillingBlow : ThoughtSource<KillingBlowEvent>
{
    internal override void Handle(KillingBlowEvent e)
    {
        if (e.World.Resolve(e.SourceId) is Actor actor)
            actor.Log.Write($"I defeated [{e.World.ResolveOrNull<Actor>(e.TargetId)}] !");
    }
}
