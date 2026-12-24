using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Entities;

namespace Project1.Core.Interactions
{
    sealed class InteractionSwapCarried : InteractionWorker
    {
        internal override void OnFinish(Interaction i)
        {
            var a = i.Actor;
            var t = i.Target; 
            var item = t.Object as Entity;
            var global = item.Global;
            var actor = a as Actor;
            var prevCarried = actor.Hauled;
            prevCarried.Slot.Clear();
            //prevCarried.Spawn(a.Map, global);
            EntitySystem.Spawn(prevCarried, a.Map, global, Vector3.Zero);
            actor.Inventory.Haul(item);
        }
    }
}
