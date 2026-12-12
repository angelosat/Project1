using Project1.Core.Entities.Actors;

namespace Project1.Core.Systems.Needs;

internal static class NeedsSystem
{
    extension(Actor actor)
    {
        public float this[NeedDef need] => actor.Needs.GetPercentage(need);
    }
}
