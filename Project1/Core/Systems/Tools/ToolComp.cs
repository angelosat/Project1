using Microsoft.Xna.Framework;
using Project1.Core.Animations;
using Project1.Core.Entities;
using Project1.Core.Entities.Stats;
using Project1.Core.Entities.Stats.Resolvers;
using Project1.Core.Helpers;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Quality;
using Project1.Core.Systems.Stats;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System.Collections.Generic;
using System.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Project1.Core.Systems.Tools;

public sealed class ToolComp : EntityComp<ToolComp.Spec>
{
    float? baseSpeed, baseWork;

    readonly Dictionary<StatBonusDef, float> ItemEnhancements = [];

    readonly List<ToolUseDef> Skills = [];

    Dictionary<GearAttributeDef, GearAttributeRuntime> Attributes = [];

    public readonly Dictionary<StatBonusDef, float> ActorEnhancements = [];

    public CraftsmanshipDef Craftsmanship = CraftsmanshipDefOf.Standard;

    public readonly Dictionary<StatDef, float> IntrinsicStats = [];

    public readonly Dictionary<StatDef, float> StatContributions = [];
    public readonly Dictionary<StatKey, float> StatContributionsNew = [];

    public GearProfileDef ToolDef;

    //float CalculateBaseSpeed()
    //{
    //    var tool = this.Owner;
    //    var material = tool.GetMaterial(BoneDefOf.ToolHandle);
    //    var aa = 20f; // what is this?
    //    var density = Math.Max(aa, material.Density); // in case for some reason the material is air
    //    var total = aa / density;
    //    total *= tool.QualityComp.Tier.Multiplier;
    //    total = StatDefOf.ItemSpeed.Worker.CalculateItemStat(this.Owner);
    //    return total;
    //}

    float CalculateBaseWorkAmount()
    {
        var tool = this.Owner;
        var material = tool.GetMaterial(BoneDefOf.ToolHead);
        return material.Density * tool.QualityComp.Tier.Multiplier;
    }

    GroupBox GetUI()
    {
        var box = new GroupBox();
        return box;
    }

    private void RefreshStats()
    {
        this.baseSpeed = null;
        this.baseWork = null;
    }

    GearProfileDef Profile => this.Owner.Profile as GearProfileDef;

    internal override void CopyFrom(EntityComp source)
    {
        var comp = (ToolComp)source;
        //this.ToolUse = comp.ToolUse;
        this.ToolDef = comp.ToolDef;
        this.baseSpeed = comp.baseSpeed;
        this.baseWork = comp.baseWork;
        foreach (var sk in comp.Skills)
            this.Skills.Add(sk);
    }

    internal override IEnumerable<Control> GetTooltipControls()
    {
        var profile = this.Owner.Profile as GearProfileDef;
        var slot = profile.Role.Slot;
        if (profile.WeaponSkill is not null)
            yield return new LabelNew($"{profile.WeaponSkill.LabelReadable}");
        yield return new LabelNew($"{slot.LabelReadable}");
        yield return new LabelNew($"{this.Craftsmanship.LabelReadable}");

        foreach (var (stat, value) in this.StatContributions)
            yield return new LabelNew($"+{StatSystem.Format(stat, value)} {stat.LabelReadable}") { TextColorFunc = () => value > 0 ? Color.Lime : Color.Red };

        foreach (var roleControl in profile.Role.Worker.GetControls(this.Owner))
            yield return roleControl;

        //foreach (var (stat, runtime) in this.ActorStatBonuses)
        //    //yield return new LabelNew($"{runtime.Format()} {stat.Worker.GetName(stat, this.Owner)}");
        //    yield return new LabelNew($"{StatSystem.Format(stat, runtime)} {stat.Worker.GetName(stat, this.Owner)}");
        foreach (var (def, runtime) in this.Attributes)
            yield return new LabelNew($"Attribute: {def.LabelReadable} {runtime.GetResolved(this.Owner)}");
    }

    internal float? GetWorkValue(ToolUseDef toolUse)
    {
        if (this.Profile.ToolUse != toolUse)
            return null;
        return this.BaseWork;
    }

    internal override void LoadExtra(SaveTag tag)
    {
        if (tag.TryLoadDefs<StatBonusDef>("ActorBonuses", out var list))
            foreach (var b in list)
            {
                this.ActorEnhancements.Add(b, b.Worker.Calculate(this.Owner));
                //b.Worker.Apply(this.Owner, b) ;
            }
        if (tag.TryLoadDefs<StatDef>("Enhancements", out var modifiers))
            foreach (var mod in modifiers)
                if(mod is not null) // HACK
                this.StatContributions.Add(mod, 0f);
    }

    internal void OnAttackLanded(float damageContext)
    {
        this.Owner.TrackingStats.GetOrCreateStat(TrackingStatDefOf.TotalHits).Value++;
        this.Owner.TrackingStats.GetOrCreateStat(TrackingStatDefOf.TotalDamage).Value += damageContext;
    }


    internal override void PostMapLoad()
    {
        ToolSystem.BakeStats(this.Owner);
        this.RefreshStats();
    }
    internal override void PostResolve()
    {
        ToolSystem.PostLoad(this.Owner);
        var profile = (GearProfileDef)this.Owner.Profile;
        //this.Owner.SpriteComp.Body = profile.Role.Bones.Body.Clone();
        foreach(var (bonedef, sprite) in profile.BoneSprites)
        {
            var bone = this.Owner.Body.FindBone(bonedef);
            bone.SetSprite(sprite);
        }
    }

    internal override void SaveExtra(SaveTag tag)
    {
        tag.SaveDefs("ActorBonuses", this.ActorEnhancements.Keys.ToArray());
        tag.SaveDefs("Enhancements", this.StatContributions.Keys);
    }

    public void AddActorEnhancement(StatBonusDef targetDef, float value)
        => this.ActorEnhancements.Add(targetDef, value);

    public void AddItemEnhancement(StatBonusDef targetDef, float value)
        => this.ItemEnhancements.Add(targetDef, value);

    public override void OnTooltipCreated(Control tooltip)
    {
        tooltip.AddControlsBottomLeft(this.GetUI());
    }

    public override void Randomize(GameObject parent, RandomThreaded random)
        => ToolSystem.Randomize(this.Owner);

  

    public override string ToString()
    {
        if (this.Skills.Count == 0)
            return "";
        string text = "";
        foreach (var item in this.Skills)
            text += item.Name + "\n";
        return text.TrimEnd('\n');
    }

    public override void Write(IDataWriter w)
    {
        w.Write(this.Craftsmanship);
        w.Write(this.ActorEnhancements.Keys.ToArray());
        w.Write(this.StatContributions.Keys.ToArray());
        w.Write(this.StatContributions.Values);
        w.Write(this.IntrinsicStats.Keys.ToArray());
        w.Write(this.IntrinsicStats.Values.ToArray());
        w.Write(this.Attributes.Keys);
    }

    public override void Read(IDataReader r)
    {
        this.Craftsmanship = r.ReadDef<CraftsmanshipDef>();
        var actorBonuses = r.ReadListDef<StatBonusDef>();
        foreach (var b in actorBonuses)
            this.ActorEnhancements.Add(b, b.Worker.Calculate(this.Owner));
        var statMods = r.ReadListDef<StatDef>();
        var statModsValues = r.ReadListSingle();
        var dic = statMods.Zip(statModsValues);
        foreach (var (stat, value) in dic)
            this.StatContributions[stat] = value;

        var intrinsicStatDefs = r.ReadListDef<StatDef>();
        var intrinsicStatValues = r.ReadListSingle();
        foreach (var (stat, val) in intrinsicStatDefs.Zip(intrinsicStatValues))
            this.IntrinsicStats[stat] = val;

        var attributes = r.ReadListDef<GearAttributeDef>();
        this.Attributes = attributes.ToDictionary(def => def, def => new GearAttributeRuntime(def));
    }

    internal void AddAttribute(GearAttributeDef def)
        => this.Attributes.Add(def, new(def));

    internal float GetAttribute(GearAttributeDef def)
        => this.Attributes[def].GetResolved(this.Owner);

    internal IEnumerable<(GearAttributeDef attribute, float value)> GetAttributes()
        => this.Attributes.Values.Select(r => (r.Def, r.GetResolved(this.Owner)));

    internal bool TryGetAttribute(GearAttributeDef def, out float value)
    //=> this.Attributes[def].GetResolved(this.Owner);
    {
        if (this.Attributes.TryGetValue(def, out var att))
        {
            value = att.GetResolved(this.Owner);
            return true;
        }
        value = default;
        return false;
    }

    //public float Armor => this.IntrinsicStats.GetValueOrDefault(StatDefOf.Armor);
    public float Armor => this.Attributes.GetValueOrDefault(GearAttributeDefOf.Armor)?.GetResolved(this.Owner) ?? 0f;

    public float Damage => this.Attributes.GetValueOrDefault(GearAttributeDefOf.Damage)?.GetResolved(this.Owner) ?? 0f;

    //public float BaseSpeed => this.baseSpeed ??= this.CalculateBaseSpeed();

    public float BaseWork => this.baseWork ??= this.CalculateBaseWorkAmount();

    public override EntityCompDef CompDef => EntityCompDefOf.Tool;

    public override string Name { get; } = "Tool";

  

    public new class Spec : Spec<SpriteComp>
    {
        public readonly ToolUseDef ToolUse;

        public Spec(ToolUseDef toolUse)
        {
            this.ToolUse = toolUse;
        }
    }
}
