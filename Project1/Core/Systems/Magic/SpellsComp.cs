using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Serialization;
using Project1.Core.Simulation;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Magic;

public class SpellsComp : EntityComp
{
    readonly Dictionary<SpellDef, SimulationTick> Cooldowns = [];

    HashSet<SpellDef> Spellbook = [];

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

    internal override GroupBox GetDetailedGui()
    {
        var list = new ListBoxNoScroll<SpellDef>(spell => new LabelNew(() => spell.LabelReadable)
        {
            HoverFunc = () =>
            {
                var text = string.Join('\n', [
                    spell.LabelReadable,
                    spell.Cost
                    ,
                    string.Join('\n', spell.EffectsNew.Select(e=>
                    e.ToString((Actor)this.Owner)))
                ]);
                return text;
            }
        });
        list.AddItems(this.Spells);
        return list;
    }

    public override void Write(IDataWriter w)
        => w.Write(this.Spellbook);

    public override void Read(IDataReader r)
    {
        this.Spellbook = [.. r.ReadListDef<SpellDef>()];
    }
}
