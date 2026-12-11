using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Stats;
using Project1.Framework.Events;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Entities.Actors;

public sealed class ActorStatTracker(Actor actor)
{
    readonly Actor Actor = actor;

    private float ResolveBonus(StatKey key)
        => this.Actor.Effects.GetStatMod(key);

    private float ResolveValue(StatKey key)
        => key.StatDef.BaseValue + key.StatDef.Worker.CalculateActorStat(key, this.Actor);

    Dictionary<StatKey, StatRuntimeNew> StatsNew => field ??= StatSystem.AllKeys.ToDictionary(a => a, a => new StatRuntimeNew(a));

    internal string Breakdown(StatKey key)
    {
        this.GetResolved(key);
        var runtime = this.StatsNew[key];

        return $"{key.StatDef.LabelReadable}: {StatSystem.Format(key.StatDef, runtime.Value)} (base) + {StatSystem.Format(key.StatDef, runtime.Mod)} (bonus)";
    }

    internal ChangeNotifier GetNotifier(StatKey key) =>
        this.StatsNew[key].Notifier;

    internal void MarkDirty()
    {
        foreach (var stat in this.StatsNew.Values)
            stat.MarkDirty();
    }

    internal void MarkDirty(StatKey key) =>
        this.StatsNew[key].MarkDirty();

    internal string ResolveAndFormat(StatKey key)
    {
        var runtime = this.StatsNew[key];
        var value = this.GetResolved(key);
        return $"{StatSystem.Format(key.StatDef, value)}"; // +{StatSystem.Format(def, runtime.Bonus)}";
    }

    public IEnumerable<StatKey> GetAllStatKeys() =>
      this.StatsNew.Keys;

    public IEnumerable<StatRuntimeNew> GetAllStatRuntimesNew() =>
      this.StatsNew.Values;

    public float GetResolved(StatKey key)
    {
        //var runtime = this.Stats[def];
        var runtime = this.StatsNew[key];
        if (runtime.Dirty)
        {
            runtime.Mod = ResolveBonus(key);
            runtime.Value = ResolveValue(key);
            runtime.Dirty = false;
        }
        return runtime.Value + runtime.Mod;
    }
}
