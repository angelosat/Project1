using Project1.Core.Interactions;
using Project1.Core.Systems.Inventory;

namespace Project1.Core.Systems.Consumables;

internal class Interaction_ActivateCarried : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.Timed;
    internal override void OnSuccess(Interaction i)
    {
        var carried = i.Actor.Hauled;
        //carried.Consume(1);
        //var comp = carried.Consumable;
        //comp.ApplyEffects(i.Actor);
        ConsumableSystem.Activate(carried, i.Actor);
    }
}
