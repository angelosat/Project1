using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Systems.Stats;
using Project1.Framework.Events;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Entities.Actors;

public sealed class ActorStatTracker(Actor actor)
{
    readonly Actor Actor = actor;

    private void ResolveBonus(StatDef def, StatRuntime runtime) => 
        runtime.Mod = this.Actor.Effects.GetStatMod(def);

    private void ResolveValue(StatDef def, StatRuntime runtime) => 
        runtime.Value = def.BaseValue + def.Worker.CalculateActorStat(def, this.Actor);

    private float ResolveBonus(StatKey key)
        => this.Actor.Effects.GetStatMod(key);

    private float ResolveValue(StatKey key)
        => key.StatDef.BaseValue + key.StatDef.Worker.CalculateActorStat(key, this.Actor);

    Dictionary<StatDef, StatRuntime> Stats => field ??= StatSystem.ActorStats.ToDictionary(a => a, a => new StatRuntime(a));
    Dictionary<StatKey, StatRuntimeNew> StatsNew => field ??= StatSystem.AllKeys.ToDictionary(a => a, a => new StatRuntimeNew(a));

    internal string Breakdown(StatDef def)
    {
        this.GetResolved(def);
        var runtime = this.Stats[def];

        return $"{def.LabelReadable}: {StatSystem.Format(def, runtime.Value)} (base) + {StatSystem.Format(def, runtime.Mod)} (bonus)";
    }
    internal string Breakdown(StatKey key)
    {
        this.GetResolved(key);
        var runtime = this.StatsNew[key];

        return $"{key.StatDef.LabelReadable}: {StatSystem.Format(key.StatDef, runtime.Value)} (base) + {StatSystem.Format(key.StatDef, runtime.Mod)} (bonus)";
    }
    internal ChangeNotifier GetNotifier(StatDef def) =>
        this.Stats[def].Notifier;
    internal ChangeNotifier GetNotifier(StatKey key) =>
        this.StatsNew[key].Notifier;

    internal void MarkDirty()
    {
        foreach (var stat in this.Stats.Values)
            stat.MarkDirty();
    }

    internal void MarkDirty(StatDef stat) =>
        this.Stats[stat].MarkDirty();

    internal string ResolveAndFormat(StatDef def)
    {
        var runtime = this.Stats[def];
        var value = this.GetResolved(def);
        return $"{StatSystem.Format(def, value)}"; // +{StatSystem.Format(def, runtime.Bonus)}";
    }
    internal string ResolveAndFormat(StatKey key)
    {
        var runtime = this.StatsNew[key];
        var value = this.GetResolved(key);
        return $"{StatSystem.Format(key.StatDef, value)}"; // +{StatSystem.Format(def, runtime.Bonus)}";
    }
    public IEnumerable<StatDef> GetAllStatDefs() =>
        this.Stats.Keys;
    public IEnumerable<StatKey> GetAllStatKeys() =>
      this.StatsNew.Keys;

    public IEnumerable<StatRuntime> GetAllStatRuntimes() =>
        this.Stats.Values;
    public IEnumerable<StatRuntimeNew> GetAllStatRuntimesNew() =>
      this.StatsNew.Values;

    public float GetResolved(StatDef def)
    {
        var runtime = this.Stats[def];
        if (runtime.Dirty)
        {
            ResolveBonus(def, runtime);
            ResolveValue(def, runtime);
            runtime.Dirty = false;
        }
        return runtime.Value + runtime.Mod;
    }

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
    //public float GetResolved(StatDef statDef, Def? targetDef)
    //{
    //    //var runtime = this.Stats[def];
    //    var runtime = this.StatsNew[key];
    //    if (runtime.Dirty)
    //    {
    //        runtime.Mod = ResolveBonus(key);
    //        runtime.Value = ResolveValue(key);
    //        runtime.Dirty = false;
    //    }
    //    return runtime.Value + runtime.Mod;
    //}
}
