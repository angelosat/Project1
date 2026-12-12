using Project1.Core.Entities.Actors;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Entities.Stats.Resolvers;

public record struct StatKey(StatDef StatDef, Def? TargetDef)
{
    public override readonly string ToString() =>
        $"{this.StatDef.LabelReadable}"
        + (this.TargetDef is not null ? $":{this.TargetDef.LabelReadable}" : string.Empty);
}

public abstract class StatResolver
{
    internal virtual string Format(StatDef def, Entity item)
        => def.LabelReadable;

    internal virtual string Format(StatKey key, Entity item)
        => key.StatDef.LabelReadable;

    internal virtual IEnumerable<StatKey> GetKeys(StatDef statDef)
        => [new StatKey(statDef, null)];

    internal virtual bool IsApplicable(StatDef statDef, ActorDnaDef actorDef) => true;

    public virtual float CalculateActorStat(StatDef def, Actor actor) => 0;

    public virtual float CalculateActorStat(StatKey key, Actor actor)
    {
        if (key.TargetDef is null)
            return this.CalculateActorStat(key.StatDef, actor);
        else
            return this.CalculateActorStatInt(key, actor);
    }

    public virtual float CalculateActorStatInt(StatKey key, Actor actor) => 0;

    public virtual string GetName(StatDef def, Entity item) => def.LabelReadable;
}

public abstract class StatResolver<T> : StatResolver where T : Def
{
    public StatResolver()
    {

    }
    public virtual bool IsApplicable(StatKey key, ActorDnaDef actorDef)
    {
        if (key.TargetDef is null)
            return this.IsApplicable(key.StatDef, actorDef);
        else
            return this.IsApplicableInt(key.StatDef, (T)key.TargetDef, actorDef);
    }
    protected virtual bool IsApplicableInt(StatDef statDef, T targetDef, ActorDnaDef actorDef) => true;

    protected abstract float CalculateActorStat(StatDef statDef, T targetDef, Actor actor);// => 0;// def.BaseValue;

    internal override sealed string Format(StatKey key, Entity item)
        => $"{base.Format(key, item)}:{key.TargetDef!.LabelReadable}";

    internal override IEnumerable<StatKey> GetKeys(StatDef statDef)
       => Def.Get<T>().Select(t => new StatKey(statDef, t));

    public override float CalculateActorStatInt(StatKey key, Actor actor)
        => this.CalculateActorStat(key.StatDef, (T)key.TargetDef, actor);
}
