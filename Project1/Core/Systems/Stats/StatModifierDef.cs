using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Stats;
using System;

namespace Project1.Core.Entities.Stats
{
    public enum DurationTypes { Permanent, Finite }
    sealed class StatModifierDef : Def
    {
        public StatDef Source;
        public Func<Actor, float, float> Mod;
        public DurationTypes DurationType;
        public int BaseDurationInTicks = 0;
        public StatModifierDef(string name, StatDef source) : base(name)
        {
         
            this.Source = source;
        }

        static public readonly StatModifierDef WalkSpeedHaulingWeight = new StatModifierDef("WalkSpeedHaulingWeight", StatDefOf.MoveSpeed)
        {
            DurationType = DurationTypes.Permanent,
            Mod = (a,v)=>
            {
                var encumberance = StatDefOf.Encumberance.CalculateFor(a);
                var carryingw = a.Hauled?.TotalWeight ?? 0;
                if (carryingw == 0)
                    return v;
                return .5f + .5f * (1 - encumberance);
            }
        };
    }
}
