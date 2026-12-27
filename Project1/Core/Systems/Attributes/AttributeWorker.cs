using Project1.Core.Entities.Actors;

namespace Project1.Core.Systems.Attributes;

public abstract class AttributeWorker
{
    public abstract void Tick(Actor obj, AttributeRuntime attributeStat);
    internal virtual void Award(Actor obj, AttributeRuntime attributeStat, float p)
    {
        attributeStat.AddToProgress(p);
    }

    //internal virtual float GetStatMod(StatDef stat, int level) => 0f;
}
