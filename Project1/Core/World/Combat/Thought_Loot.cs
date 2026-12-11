using Project1.Core.Entities.Actors;
using Project1.Core.Systems;
using Project1.Core.Systems.Thoughts;

namespace Project1.Core.World.Combat;

sealed class Thought_Loot : ThoughtSource<ActorLootedItemEvent>
{
    internal override void Handle(ActorLootedItemEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        if (e.ItemId == EntityRefId.Null)
        {
            actor.AI.State.Log.Write($"There was nothing to loot");
            return;
        }
        var item = e.World.Resolve(e.ItemId);
        actor.AI.State.Log.Write($"Looted [{item.Name}]");
    }
}
