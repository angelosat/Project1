using Project1.Core.Entities;
using Project1.Core.Simulation;
using System.Collections.Generic;

namespace Project1.Core.Systems.Magic;

public class SpellsComp : EntityComp
{
    readonly Dictionary<SpellDef, SimulationTick> Cooldowns = [];

    readonly HashSet<SpellDef> Spellbook = [];

    internal void Add(SpellDef spell)
        => this.Spellbook.Add(spell);

    internal bool IsOnCooldown(SpellDef spell)
    {
        if (this.Cooldowns.TryGetValue(spell, out var tick) && 
            this.Owner.World.CurrentTick < tick)
            return true;
        this.Cooldowns.Remove(spell);
        return false;
    }

    internal void TriggerCooldown(SpellDef spell, SimulationTick finishTick)
        => this.Cooldowns[spell] = finishTick;

    public override EntityCompDef CompDef => EntityCompDefOf.Abilities;

    public override string Name => "Spellbook";

    public IReadOnlySet<SpellDef> Spells => this.Spellbook;
}
