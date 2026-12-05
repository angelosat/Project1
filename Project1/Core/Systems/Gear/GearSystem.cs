using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework;

namespace Project1.Core.Systems.Gear;

[EnsureStaticCtorCall]
internal static class GearSystem
{
    extension(Entity actor)
    {
        public Entity this[GearSlotDef slot] => actor.Gear.GetGear(slot);
    }
}
