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
    sealed class SpellbookEntry(SpellDef spell, SimulationTick cooldown, int experience = 0)
        : ISerializableNewNew<SpellbookEntry>
    {
        internal SpellDef Spell = spell;
        internal SimulationTick Cooldown = cooldown;
        internal int Experience = experience;

        public static SpellbookEntry Create(IDataReader r)
            => new(r.ReadDef<SpellDef>(), (SimulationTick)r.ReadUInt64(), r.ReadInt32());

        public IDataWriter Write(IDataWriter w)
            => w.Write(this.Spell)
                .Write(this.Cooldown)
                .Write(this.Experience);
    }

    readonly Dictionary<SpellDef, SimulationTick> Cooldowns = [];
    Dictionary<SpellDef, SpellbookEntry> Runtimes = [];

    //HashSet<SpellDef> Spellbook = [];

    internal void Add(SpellDef spell)
        //=> this.Spellbook.Add(spell);
        => this.Runtimes.Add(spell, new(spell, cooldown: 0));

    internal bool IsOnCooldown(SpellDef spell)
        => this.Owner.World.CurrentTick < this.Runtimes[spell].Cooldown;
    //{


    //    if (this.Cooldowns.TryGetValue(spell, out var tick) && 
    //        this.Owner.World.CurrentTick < tick)
    //        return true;
    //    this.Cooldowns.Remove(spell);
    //    return false;
    //}

    internal void TriggerCooldown(SpellDef spell, SimulationTick finishTick)
        //=> this.Cooldowns[spell] = finishTick;
        => this.Runtimes[spell].Cooldown = finishTick;
        //=> this.Runtimes.Update(spell, s=>new(s, s.Cooldown = finishTick, s.Experience));

    public override EntityCompDef CompDef => EntityCompDefOf.Abilities;

    public override string Name => "Spellbook";

    public IReadOnlyCollection<SpellDef> Spells => this.Runtimes.Keys;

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
        //=> w.Write(this.Spellbook);
        => w.WriteNew(this.Runtimes.Values);

    public override void Read(IDataReader r)
    {
        //this.Spellbook = [.. r.ReadListDef<SpellDef>()];
        this.Runtimes = r.ReadListNewNew<SpellbookEntry>().ToDictionary(e => e.Spell);
    }
}
