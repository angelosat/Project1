using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Stats;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Effects;

public abstract record EffectConfig : ISerializableNewNew<EffectConfig>
{
    public abstract EffectDef Def { get; }

    public float Score(Actor actor)
        => this.Def.Worker.Score(actor, this);

    public abstract string GetString(float scale);

    public override string ToString()
        => this.GetString(1f);

    internal string ToString(Actor actor) => this.GetString(actor.Stats.GetResolved(StatDefOf.SpellPowerBonus));

    public abstract EffectData CreateData(EffectMetaData metaData);

    public static EffectConfig Create(IDataReader r)
    {
        var def = r.ReadDef<EffectDef>();
        var config = (EffectConfig)Activator.CreateInstance(def.ConfigClass);
        return config.Read(r);
    }

    public IDataWriter Write(IDataWriter w)
    {
        w.Write(this.Def);
        this.WriteInt(w);
        return w;
    }

    protected virtual void WriteInt(IDataWriter w) { }
    
    EffectConfig Read(IDataReader r)
    {
        this.ReadInt(r);
        return this;
    }

    protected virtual void ReadInt(IDataReader r) { }

    internal virtual IEnumerable<string> ConfigErrors() => [];

    
}

