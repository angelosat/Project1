using Project1.Core.Entities.Actors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Project1.Core.Entities.Stats.Resolvers;

//internal record StatKey(StatDef StatDef);
//internal sealed record StatKey<T>(StatDef StatDef, T TargetDef) : StatKey(StatDef) where T : Def;

//internal record struct StatKey<T>(StatDef StatDef, T? TargetDef) where T : Def;
public record struct StatKey(StatDef StatDef, Def? TargetDef)
{
    public override readonly string ToString() =>
        $"{this.StatDef.LabelReadable}" 
        + (this.TargetDef is not null ? $":{this.TargetDef.LabelReadable}" : string.Empty);
}

public abstract class StatResolver
{
    internal virtual IEnumerable<StatKey> GetKeys(StatDef statDef)
      => [new StatKey(statDef, null)];

    [Obsolete]
    public virtual float CalculateActorStat(StatDef def, Actor actor) => 0;// def.BaseValue;
    public virtual float CalculateActorStat(StatKey key, Actor actor) //=> 0;// def.BaseValue;
    {
        if (key.TargetDef is null)
            return this.CalculateActorStat(key.StatDef, actor);
        else
            return this.CalculateActorStatInt(key, actor);
    }
    public virtual float CalculateActorStatInt(StatKey key, Actor actor) => 0;// def.BaseValue;

    internal virtual bool IsApplicable(StatDef statDef, ActorDnaDef actorDef) => true;
    public virtual string GetName(StatDef def, Entity item) => def.LabelReadable;

    internal virtual string Format(StatDef def, Entity item)
        => def.LabelReadable;
    internal virtual string Format(StatKey key, Entity item)
       => key.StatDef.LabelReadable;
}
public abstract class StatResolver<T> : StatResolver where T : Def
{
    public StatResolver()
    {
        
    }
    public override float CalculateActorStatInt(StatKey key, Actor actor)
        => this.CalculateActorStat(key.StatDef, (T)key.TargetDef, actor);
    //protected virtual float CalculateActorStat(T key, Actor actor) => 0;// def.BaseValue;
    protected abstract float CalculateActorStat(StatDef statDef, T targetDef, Actor actor);// => 0;// def.BaseValue;

    //internal IEnumerable<StatKey<T>> GetKeys(StatDef statDef) => [new StatKey<T>(statDef, this.TargetDef)];
    //internal IEnumerable<StatKey> GetKeys(StatDef statDef)
    //    => this.TargetDefType is not null
    //        ? Def.Get(this.TargetDefType).Select(t => new StatKey(statDef, t))
    //        : [new StatKey(statDef, null)];
    internal override IEnumerable<StatKey> GetKeys(StatDef statDef)
       => Def.Get<T>().Select(t => new StatKey(statDef, t));

    //internal virtual T? TargetDef => null;
    //protected virtual Type TargetDefType => null;

    //public virtual float CalculateItemStat(Entity item) => 1f;
    //public virtual float CalculateActorStat(StatDef def, Actor actor) => 0;// def.BaseValue;

    internal override string Format(StatKey key, Entity item)
        => $"{base.Format(key, item)}:{key.TargetDef!.LabelReadable}";
}
