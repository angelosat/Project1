using Project1.Core.Entities.Stats;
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

    Dictionary<StatDef, StatRuntime> Stats => field ??= StatSystem.ActorStats.ToDictionary(a => a, a => new StatRuntime(a));

    internal string Breakdown(StatDef def)
    {
        this.GetResolved(def);
        var runtime = this.Stats[def];

        return $"{def.LabelReadable}: {StatSystem.Format(def, runtime.Value)} (base) + {StatSystem.Format(def, runtime.Mod)} (bonus)";
    }

    internal ChangeNotifier GetNotifier(StatDef def) =>
        this.Stats[def].Notifier;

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

    public IEnumerable<StatDef> GetAllStatDefs() =>
        this.Stats.Keys;

    public IEnumerable<StatRuntime> GetAllStatRuntimes() =>
        this.Stats.Values;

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
}
