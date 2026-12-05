using Project1.Core.Entities.Actors;
using Project1.Framework;

namespace Project1.Core.Systems.Attributes;

[EnsureStaticCtorCall]
internal static class AttributesSystem
{
    extension(Actor actor)
    {
        public int this[AttributeDef attribute] => actor.Attributes.GetLevel(attribute);
    }
}
