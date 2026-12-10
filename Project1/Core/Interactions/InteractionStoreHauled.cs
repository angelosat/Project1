using Project1.Core.Interactions;
using Project1.Core;
using Project1.Core.Networking.Entities;
using Project1.Core.Systems.Inventory;
using System;

namespace Project1.Core.Interactions
{
    sealed class InteractionStoreCarriedLogic : InteractionLogic
    {
        internal override void OnFinish(Interaction i)
        {
            var actor = i.Context.Actor;
            actor.Inventory.StoreHauled();
            //if (!actor.IsHauling)
            //    throw new InvalidOperationException($"Tried store hauled action without hauled item.");
            //InventorySystem.Give(actor, actor.Hauled, out _);
        }
    }
    //class InteractionStoreHauled : Interaction
    //{
    //    public InteractionStoreHauled()
    //        : base(
    //        "Put in inventory",
    //        0
    //        )
    //    {
    //    }
        
    //    public override void Perform()
    //    {
    //        if (Actor.Net.IsClient)
    //            return;
    //        var actor = this.Actor;
    //        var target = this.Target;
    //        var cachedObject = target.Object;
    //        //actor.StoreCarried();
    //        //actor.Log.Write(string.Format("Stored {0} in inventory", cachedObject));
    //        PacketEntityStoreHauled.Send(actor);
    //    }
    //}
}
