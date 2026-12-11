using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Effects;

public class EntityEffectRuntime
    : ISaveableNewNew<EntityEffectRuntime>, ISerializableNew<EntityEffectRuntime>
{
    bool _aborted;

    bool _finishCalled;

    readonly AccumulatorWithRateNew Accumulator = new();
    internal SimulationTick StartTick;

    internal int TicksRemaining;// = IndefiniteTickCount;
    public readonly float? Budget;
    public EffectData Dto;
    public readonly float Magnitude;
    public float QualityMultiplier;
    public readonly Def? Target;
    public readonly int TicksPerUnit;

    EntityEffectRuntime()
    {

    }

    public EntityEffectRuntime(EffectData dto, EffectSchedule schedule)
    {
        this.Dto = dto;
        this.TicksRemaining = schedule.TickCount;
        //this.Accumulator.Rate = schedule.TickInterval.IsInfinite ? 0 : 1f / schedule.TickInterval;
        this.Accumulator.Interval = schedule.TickInterval.IsInfinite ? 0 : schedule.TickInterval;
    }

    internal void Abort() => this._aborted = true;

    internal void Finish(Actor actor)
    {
        if (this._finishCalled)
            return;

        this._finishCalled = true;
        this.Dto.Finish(actor);
    }

    internal IEnumerable<(StatKey statKey, float value)> GetStatModifiersNew()
        => this.Dto.Def.Worker.GetStatModifiersNew();

    internal string GetString()
    {
        var text = new List<string>(2)
        {
            $"{this.Dto.GetString()}"
        };
        if (this.Accumulator.Interval > 0 && this.TicksRemaining > 1)
        {
            text.Add($"every {this.Accumulator.Interval.FormatRealTime()}");
        }
        return string.Join(' ', text);
    }

    internal bool Matches(EffectConfig inc)
        => this.Dto.Matches(inc);

    internal void Start(Actor actor)
    {
        this.StartTick = actor.World.CurrentTick;
        this.Dto.Start(actor);
    }

    internal void Tick(Actor actor)
    {
        this.Accumulator.Tick(out var ticks);

        for (int i = 0; i < ticks; i++)
        {
            if (this.TicksRemaining is 0)
                break;

            if (this.TicksRemaining != Ticks.Indefinite)
                this.TicksRemaining--;
            this.Dto.Perform(actor);
        }

        if (this.TicksRemaining is 0)
            this.IsExpired = true;

        // Handle duration-based expiration independently.
    }

    internal SimulationDuration? Duration { get; init; }
    internal bool IsExpired { get; private set; }
    internal SimulationDuration? TickInterval { get; init; }

    public Control GetGui()
    {
        return new Label($"Effect: {this.Def.Name}");
    }

    public SimulationDuration? GetRemainingDuration()
    {
        if (this.TicksRemaining == Ticks.Indefinite
            || this.Accumulator.Interval == SimulationDuration.Zero)
            return null;

        float remainingProgress = this.TicksRemaining - this.Accumulator.Progress;
        int remainingTicks = checked((int)Math.Ceiling(
            remainingProgress * this.Accumulator.Interval));

        return new(remainingTicks);
    }

    public override string ToString()
    //=> EffectsUtils.GetString(this.Def, this.Target, this.QualityMultiplier);
    {
        //var basestring = $"{this.Dto.Def.Verb} {(int)(effect.BaseMagnitude * multiplier)} {target?.LabelReadable}";
        var basestring = $"{this.Dto.Def.Verb} {this.Dto.Def.LabelReadable}"; // TODO
        if (this.Duration is { } dur)
            if (dur > 0)
                //basestring += $" for {TimeSpan.FromMinutes(Ticks.PerGameMinute * effect.BaseDuration)}";
                basestring += $" for {Ticks.ToString(dur)}";
        return basestring;
    }

    public EffectDef Def => this.Dto.Def;
    public bool IsFinished => this._aborted || (this.RemainingBudget.HasValue && this.RemainingBudget == 0);

    public bool IsInstant =>
        this.Duration is { Value: 0 } &&
        this.TickInterval is null;
    public float? RemainingBudget { get; private set; }

    #region ISaveableNewNew implementations
    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        this.Def.Save(tag, "Def");
        this.Target.Save(tag, "Target");
        if (this.RemainingBudget.HasValue)
            tag.Save("Budget", this.RemainingBudget.Value);
        this.TicksPerUnit.Save(tag, "Rate");
        tag.Save("StartTick", this.StartTick);
        if (this.Duration.HasValue)
            tag.Save("Duration", this.Duration.Value);
        return tag;
    }
    public static EntityEffectRuntime Create(SaveTag tag)
    {
        var def = tag.LoadDef<EffectDef>("Def");
        var target = tag.LoadDef<Def>("Target");
        //var value = tag.LoadInt("Value");
        float? budget = null;
        if (tag.TryLoadSingle("Budget", out var b)) budget = b;
        var rate = tag.LoadInt("Rate");
        var starttick = tag.LoadUlong("StartTick");
        int? duration = null;
        if (tag.TryLoadInt("Duration", out var dur))
            duration = dur;
        //return new EntityEffectRuntime(def, target) { 
        //    StartTick = starttick,
        //    Duration = duration,
        //};

        return new EntityEffectRuntime()
        {
            Dto = null, // HACK
            StartTick = starttick,
            Duration = duration,
        };
    }
    #endregion
    #region ISerializableNew implementations
    public void Write(IDataWriter w)
    {
        w.Write(this.Def);
        w.Write(this.Target);
        w.Write(this.Budget.HasValue);
        if (this.Budget.HasValue)
            w.Write(this.Budget.Value);

        w.Write(this.TicksPerUnit);
        w.Write(this.StartTick);
        w.Write(this.Duration.HasValue);
        if (this.Duration.HasValue)
            w.Write(this.Duration.Value);
        w.Write(this.QualityMultiplier);
        //w.Write(this.TicksRemaining);
    }
    public static EntityEffectRuntime Create(IDataReader r)
    {
        var def = r.ReadDef<EffectDef>();
        var target = r.ReadDef();

        int? value = r.ReadBoolean() ? r.ReadInt32() : null;
        var rate = r.ReadInt32();
        var starttick = (SimulationTick)r.ReadUInt64();
        int? duration = null;
        if (r.ReadBoolean())
            duration = r.ReadInt32();
        var multiplier = r.ReadSingle();
        //var ticksRemaining = r.ReadInt32();
        var accrate = r.ReadSingle();
        //var fx = new EntityEffectRuntime(def, target, value, rate, duration, multiplier)
        //{
        //    StartTick = starttick,
        //};
        var fx = new EntityEffectRuntime()
        {
            Dto = null, // HACK
            StartTick = starttick,
            Duration = duration,
            //TicksRemaining = ticksRemaining
        };
        throw new Exception();
        //fx.Accumulator.Rate = accrate;
        return fx;
    }

    public EntityEffectRuntime Read(IDataReader r) => throw new System.Exception();
    #endregion
}

public record struct EntityEffectKey(EffectDef Def, Def? Target);

public record struct EntityEffectSpec(EffectDef Def, Def? Target, int Magnitude)
{
    public EntityEffectSpec(EffectDef Def, int Magnitude) : this(Def, null, Magnitude) { }
}
