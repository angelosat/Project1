using Microsoft.Xna.Framework;
using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats.Resolvers;
using System.Collections.Generic;

namespace Project1.Core.Systems.Effects;

public abstract class EntityEffectWorker
{
    internal virtual void Finish(Actor actor, EffectData dto) { }

    internal virtual IEnumerable<(StatKey statKey, float value)> GetStatModifiersNew() => [];

    internal abstract string GetString(EffectData dto);

    internal abstract void Perform(Actor actor, EffectData dto);

    internal virtual float Score(Actor actor, EffectConfig config) => 0f;

    internal virtual void Start(Actor actor, EffectData dto) { }
}

public abstract class EntityEffectWorker<TConfig, TData> : EntityEffectWorker
    where TData : EffectData<TConfig>
    where TConfig : EffectConfig
{
    protected virtual string GetString(TData dto) => string.Empty;

    protected virtual void OnFinish(Actor actor, TData dto) { }

    protected virtual void OnPerform(Actor actor, TData dto) { }

    protected virtual void OnStart(Actor actor, TData dto) { }

    protected virtual void OnTick(Actor actor, EntityEffectRuntime runtime) { }

    protected virtual float Score(Actor actor, TConfig dto) => 0f;

    internal virtual string Description(TData dto) => string.Empty;

    internal override sealed void Finish(Actor actor, EffectData dto)
    {
        if (actor.Net.IsClient)
            return;
        this.OnFinish(actor, (TData)dto);
    }

    internal sealed override string GetString(EffectData dto)
        => this.GetString((TData)dto);
    internal virtual string GetString(EffectDef def, Def? context, int magnitude)
        => $"{def.Verb} [{magnitude}] {context?.LabelReadable}";

    internal virtual Color GetTint(EntityEffectRuntime runtime) => Color.White;

    internal virtual string Label(EffectDef def, Def? context) => $"{def.Verb} {context?.LabelReadable}";

    internal override sealed void Perform(Actor actor, EffectData dto)
    {
        if (actor.Net.IsClient)
            return;
        this.OnPerform(actor, (TData)dto);
    }

    internal override sealed float Score(Actor actor, EffectConfig dto)
        => this.Score(actor, (TConfig)dto);

    internal override sealed void Start(Actor actor, EffectData dto)
    {
        if (actor.Net.IsClient)
            return;
        this.OnStart(actor, (TData)dto);
    }

    internal void Tick(Actor actor, EntityEffectRuntime runtime)
    {
        if (actor.Net.IsClient)
            return;
        this.OnTick(actor, runtime);
    }
    internal virtual Color Tint(TData dto) => Color.White;
}
