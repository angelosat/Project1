using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.World.Frontiers;
using Project1.Framework.Interfaces;
using System;

#nullable enable

namespace Project1.Core.World.Actions;

internal sealed class WorldActionRuntime : IProgressBar
{
    internal WorldActionDef Def;

    internal readonly Actor Actor;
    //public Actor Actor => this.Data.Actor;

    internal FrontierRuntime? Frontier => field ??= this.Actor.Frontier;

    internal StaticWorld World => field ??= (StaticWorld)this.Actor.World;

    internal readonly int Max;

    public float Percentage => this.Current / this.Max;

    internal float Current;

    internal readonly WorldActionData Data;

    //public WorldActionRuntime(WorldActionDef def, WorldActionData data)
    //{
    //    this.Def = def;
    //    this.Max = (int)(def.BaseDuration * def.Worker.GetDurationMultiplier(data));
    //    this.Data = data;
    //}

    public WorldActionRuntime(Actor actor, WorldActionData data)
    {
        this.Actor = actor;
        this.Data = data;
        var def = this.Data.Def;
        this.Def = def;
        this.Max = (int)(def.BaseDuration * def.Worker.GetDurationMultiplier(actor, data));
    }

    internal void Tick()
    {
        if (this.Percentage >= 1)
            throw new InvalidOperationException("Encounter has already completed.");
        this.Current += 1;
    }

    internal void Resolve()
        //=> this.Def.Worker.Resolve(this.Data);
        //=> this.Data.Resolve();
        => this.Def.Worker.Resolve(this.Actor, this.Data);


    public string GetStatusText()
        => this.Def.Worker.GetStatusText(this);

    internal bool IsFinished => this.Percentage >= 1;
}
