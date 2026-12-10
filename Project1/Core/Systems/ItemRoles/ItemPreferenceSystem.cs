using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using Project1.Framework;

namespace Project1.Core.Systems.ItemRoles;

[EnsureStaticCtorCall]
internal static class ItemPreferenceSystem
{
    static ItemPreferenceSystem()
    {
        Registry.Register<InventoryItemAddedNewEvent>(OnInventoryItemAdded);
        Registry.Register<EntityDisposedNewEvent>(OnEntityDisposed);
    }

    private static void OnEntityDisposed(EntityDisposedNewEvent e)
    {
        foreach (var actor in e.World.GetEntities<Actor>())
            actor.AI.State.ItemPreferences.ClearItem(e.EntityId);
    }

    private static void OnInventoryItemAdded(InventoryItemAddedNewEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var item = e.World.Resolve(e.ItemId);
        actor.AI.State.ItemPreferences.TryCommitNew(item);
    }
}
