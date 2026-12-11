using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Framework.Events;

namespace Project1.Core.Systems.Stats;

public sealed class StatRuntimeNew(StatKey key)
{
    internal StatRuntimeNew(StatKey key, float value) : this(key)
    {
        this.Value = value;
    }

    internal readonly ChangeNotifier Notifier = new();

    internal StatKey Key = key;

    internal bool Dirty = true;

    internal float Value
    {
        get;
        set
        {
            field = value;
            this.Notifier.Notify();
        }
    }

    internal float Mod
    {
        get;
        set
        {
            field = value;
            //this.Notifier.Notify();
        }
    }

    internal string Format()
        => StatSystem.Format(this.Key.StatDef, this.Value);

    public override string ToString()
        => this.Format();

    internal void MarkDirty()
    {
        this.Dirty = true;
        this.Notifier.Notify();
    }
}

public sealed class StatRuntime(StatDef def)
{
    public StatRuntime(StatDef def, float value) : this(def)
    {
        this.Value = value;
    }

    public readonly ChangeNotifier Notifier = new();

    public StatDef Def = def;

    public bool Dirty = true;

    public float Value
    {
        get;
        set
        {
            field = value;
            this.Notifier.Notify();
        }
    }

    public float Mod
    {
        get;
        set
        {
            field = value;
            //this.Notifier.Notify();
        }
    }

    public string Format()
        => StatSystem.Format(this.Def, this.Value);

    public override string ToString()
        => this.Format();

    internal void MarkDirty()
    {
        this.Dirty = true;
        this.Notifier.Notify();
    }
}
