using Microsoft.Xna.Framework;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems.Stats;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Interfaces;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;
using System.Collections.Generic;


namespace Project1.Core.Systems.Skills;

public partial class SkillRuntime : Inspectable, ITooltippable, ISaveableNewNew<SkillRuntime>, IDefWrapper<SkillDef>, ISerializableNew<SkillRuntime>, INamed, IListable
{
    public SkillsComp Comp;
    public SkillDef SkillDef;
    public SkillDef Def => this.SkillDef;
    int _level = 1;
    public int Level
    {
        get => this._level + this.TotalBonus;
        set
        {
            this._level = Math.Max(1, value);
            this.LvlProgress.SetMax(GetNextLvlXp(this._level));
        }
    }
    public int TotalBonus;
    Dictionary<object, int> BonusSources = [];
    public readonly ProgressInt LvlProgress = new(10);
    const int XpToLevelBase = 10;
    public SkillRuntime() { }
    public SkillRuntime(SkillsComp owner, SkillDef def)
    {
        this.Comp = owner;
        this.SkillDef = def;
    }

    public int XpToLevelCurrent => (int)this.LvlProgress.Max;
    public float CurrentXP => this.LvlProgress.Value;
    public int TotalXp { get; private set; }
    public string Name => this.SkillDef.LabelReadable;
    public override string LabelReadable => this.Name;

    public Color? TooltipColor => null;// throw new NotImplementedException();

    static public int GetRequiredXp(int level) => XpToLevelBase * level * level;
    //static int GetNextLvlXp(int currentLvl) => (int)Math.Pow(2, currentLvl - 1) * XpToLevelBase;
    static int GetNextLvlXp(int level) 
        => GetRequiredXp(level) - GetRequiredXp(level - 1);
    static int GetLevel(int xp) => (int)(Math.Log2(xp / XpToLevelBase) + 1);
  
    internal void Award(int v)
    {
        var actor = this.Comp.Owner;
        const int debugMultiplier = 5;
        v *= debugMultiplier;
        if (this.LvlProgress.Value + v < this.LvlProgress.Max)
        {
            this.LvlProgress.ApplyWorkDelta(v);
            actor.World.Events.Post(new SkillAdjustedEvent(actor as Actor, this));
            return;
        }
        var remaining = this.LvlProgress.Value + v;
        int levelsGained = 0;
        int nextLvlXp = (int)this.LvlProgress.Max;
        do
        {
            remaining -= nextLvlXp;
            nextLvlXp = GetNextLvlXp(this.Level + levelsGained++);
        } while (remaining >= nextLvlXp);
        this.Level += levelsGained;
        this.LvlProgress.SetMax(GetNextLvlXp(this.Level));
        this.LvlProgress.SetValue(remaining);
        actor.Net.ConsoleBox.Write(Log.Entry.Notification(actor, " has reached Level ", this.Level," in ", this, "!"));
        actor.World.Events.Post(new SkillAdjustedEvent(actor as Actor, this));
        actor.World.Events.Post(new SkillLevelUpEvent(actor as Actor, this.Def));
    }
    internal enum SkillXpAwardResult { XpGain, LevelUp }
    internal SkillXpAwardResult AwardInt(int v)
    {
        const int debugMultiplier = 5;
        v *= debugMultiplier;
        if (this.LvlProgress.Value + v < this.LvlProgress.Max)
        {
            this.LvlProgress.ApplyWorkDelta(v);
            //actor.Map.Events.Post(new SkillAdjustedEvent(actor as Actor, this));
            return SkillXpAwardResult.XpGain;
        }
        var remaining = this.LvlProgress.Value + v;
        int levelsGained = 0;
        int nextLvlXp = (int)this.LvlProgress.Max;
        do
        {
            remaining -= nextLvlXp;
            nextLvlXp = GetNextLvlXp(this.Level + levelsGained++);
        } while (remaining >= nextLvlXp);
        this.Level += levelsGained;
        this.LvlProgress.SetMax(GetNextLvlXp(this.Level));
        this.LvlProgress.SetValue(remaining);
        //actor.Net.ConsoleBox.Write(Log.Entry.Notification(actor, " has reached Level ", this.Level, " in ", this, "!"));
        //actor.Map.Events.Post(new SkillAdjustedEvent(actor as Actor, this));
        //actor.Map.Events.Post(new SkillLevelUpEvent(actor as Actor, this));
        return SkillXpAwardResult.LevelUp;
    }
    public void SetValue(int level, int xp)
    {
        var oldLevel = this.Level;
        var actor = this.Comp.Owner;
        this.Level = level;
        this.LvlProgress.SetValue(xp);
        actor.World.Events.Post(new SkillAdjustedEvent(actor as Actor, this));
        if (this.Level != oldLevel)
            actor.World.Events.Post(new SkillLevelUpEvent(actor as Actor, this.Def));
    }

    public void SetLevel(int level)
    {
        var oldLevel = this.Level;
        var actor = this.Comp.Owner;
        this.Level = level;
        actor.World?.Events.Post(new SkillAdjustedEvent(actor as Actor, this));
        if (this.Level != oldLevel)
            actor.World?.Events.Post(new SkillLevelUpEvent(actor as Actor, this.Def));
    }

    public Control GetListControlGui()
    {
        var label = new BarImmediate(this.LvlProgress)
        {
            Width = 200,
            TextFunc = () => $"{this.SkillDef.LabelReadable}: {this.Level}",
            TooltipTargetFunc = () => this
            //TooltipFunc = (t) =>
            //{
            //    t.AddControlsBottomLeft(
            //        new Label(this.SkillDef.Description),
            //        new Label() { TextFunc = () => $"Current Level: {this.Level}" },
            //        new Label() { TextFunc = () => $"Experience: {this.CurrentXP} / {this.XpToLevel}" });
            //    foreach(var interaction in StatSystem.GetAffectedInteractionsFor(this.Def))
            //        t.AddControlsBottomLeft(new Label($"Improves {interaction.LabelReadable} efficiency by {this.Level}%") { TextColorFunc = () => Color.Lime });
            //}
        };
        return label;
    }

    public IEnumerable<Control> GetTooltipControls()
    {
        yield return new Label(this.SkillDef.Description);
        yield return new Label() { TextFunc = () => $"Current Level: {this.Level}" };
        yield return new Label() { TextFunc = () => $"Experience: {this.CurrentXP} / {this.XpToLevelCurrent}" };
        foreach (var interaction in StatSystem.GetAffectedInteractionsFor(this.Def))
            yield return new Label($"Improves {interaction.LabelReadable} efficiency by {this.Level}%") { TextColorFunc = () => Color.Lime };
    }

    public void Write(IDataWriter w)
    {
        w.Write(this.SkillDef);
        w.Write(this.Level);
        w.Write(this.LvlProgress.Value);
    }

    public SkillRuntime Read(IDataReader r)
    {
        this.SkillDef = r.ReadDef<SkillDef>();
        this.Level = r.ReadInt32();
        this.LvlProgress.SetValue(r.ReadInt32());
        return this;
    }
   
    public override string ToString()
    {
        return $"{this.SkillDef.LabelReadable}: {this.Level} ({this.CurrentXP} / {this.XpToLevelCurrent})";
    }

    public static SkillRuntime Create(IDataReader r) => new SkillRuntime().Read(r);

    public static SkillRuntime Create(SaveTag tag)
    {
        var skill = new SkillRuntime
        {
            SkillDef = tag.LoadDef<SkillDef>("Def"),
            //tag.TryGetTagValueOrDefault("Level", out skill._level);
            Level = tag.LoadInt("Level")
        };
        skill.LvlProgress.SetMax(GetNextLvlXp(skill.Level));
        skill.LvlProgress.SetValue((int)tag["Progress"].Value);
        skill.TotalXp = GetRequiredXp(skill.Level) + skill.LvlProgress.Value;
        return skill;
    }
    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, this.Name);
        tag.SaveDef("Def", this.Def);
        tag.Save("TotalXp", this.TotalXp);
        tag.Add(this.Level.Save("Level"));
        tag.Add(this.LvlProgress.Value.Save("Progress"));
        return tag;
    }
}
