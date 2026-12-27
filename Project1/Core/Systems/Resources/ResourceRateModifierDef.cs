using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Stats;
using System;

namespace Project1.Core.Systems.Resources;

public sealed class ResourceRateModifierDef : Def
{
    static public readonly ResourceRateModifierDef HaulingStaminaDrain = new("HaulingStaminaDrain", ResourceDefOf.Stamina)
    {
        Function =
            actor =>
            {
                var val = StatDefOf.Encumberance.CalculateFor(actor);
                var factor = .1f;
                val *= factor;
                return -val;
            },
        Type = Types.Permanent
    };

    public int BaseDurationInTicks = 0;
    Func<Actor, float> Function;
    public ResourceDef Source;
    public Types Type;

    public ResourceRateModifierDef(string name, ResourceDef source) : base(name)
    {

        this.Source = source;
    }

    public float GetRateMod(Actor parent)
    {
        return this.Function(parent);
    }

    public enum Types { Permanent, Finite }
}
