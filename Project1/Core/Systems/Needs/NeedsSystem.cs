using Project1.Core.Entities.Actors;
using Project1.Core.UI;
using Project1.Framework;

namespace Project1.Core.Systems.Needs;

[EnsureStaticCtorCall]
public static class NeedsSystem
{
    static NeedsSystem()
    {
        Registry.RegisterActorTab("Needs", typeof(NeedsMoodsUINew));
    }

    extension(Actor actor)
    {
        public float this[NeedDef need] => actor.Needs.GetPercentage(need);
    }
}
