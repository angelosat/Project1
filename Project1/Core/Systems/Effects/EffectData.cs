using Project1.Core.Entities.Actors;
using Project1.Framework.Serialization;

namespace Project1.Core.Systems.Effects;

public abstract class EffectData : ISerializable
{
    public abstract EffectDef Def { get; }

    internal EffectMetaData MetaData;

    internal virtual void Perform(Actor actor)
        => this.Def.Worker.Perform(actor, this);

    internal virtual void Start(Actor actor)
        => this.Def.Worker.Start(actor, this);

    internal virtual void Finish(Actor actor)
        => this.Def.Worker.Finish(actor, this);

    public virtual ISerializable Read(IDataReader r)
    {
        this.MetaData = EffectMetaData.Create(r);
        return this;
    }

    public virtual void Write(IDataWriter w)
    {
        w.Write(this.MetaData);
    }

    internal string GetString()
        => $"{this.Def.LabelReadable}: {this.Def.Worker.GetString(this)}";

    internal abstract bool Matches(EffectConfig inc);
}

public abstract class EffectData<T> : EffectData where T : EffectConfig
{
    internal override void Perform(Actor actor)
        => this.Def.Worker.Perform(actor, this);

    internal override void Start(Actor actor)
        => this.Def.Worker.Start(actor, this);

    internal override void Finish(Actor actor)
        => this.Def.Worker.Finish(actor, this);

    internal sealed override bool Matches(EffectConfig inc)
        => this.Def == inc.Def
           && (inc is T typed)
           && this.Matches(typed);

    protected virtual bool Matches(T inc) 
        => false;

    public abstract ISerializable Read(IDataReader r);

    public abstract void Write(IDataWriter w);
}
