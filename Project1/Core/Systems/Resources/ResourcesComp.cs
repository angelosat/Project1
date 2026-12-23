using Project1.Core.Entities;
using Project1.Core.Helpers;
using Project1.Core.UI.NamePlates;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System.Collections.Generic;

namespace Project1.Core.Systems.Resources;

public sealed class ResourcesComp : EntityComp
{

    GroupBox _cachedGui;

    readonly Dictionary<ResourceDef, ResourceRuntime> Resources = [];

    public ResourcesComp() { }

    GroupBox CachedGui
    {
        get
        {
            if (this._cachedGui is null)
            {
                this._cachedGui = new GroupBox();
                foreach (var r in this.Resources.Values)
                    this._cachedGui.AddControlsBottomLeft(r.GetControlBar());
            }
            return this._cachedGui;
        }
    }

    internal void AddModifier(ResourceRateModifier resourceRateModifier)
    {
        var resource = this.GetResource(resourceRateModifier.Def.Source);
        resource.AddModifier(resourceRateModifier);
    }

    internal void ApplyAccumulatorDelta(ResourceDef def, float delta)
    {
        var res = this.Resources[def];
        res.ApplyAccumulatorDelta(delta);
    }

    internal void ApplyAccumulatorRateDelta(ResourceDef def, float delta)
    {
        var res = this.Resources[def];
        res.ApplyAccumulatorRateDelta(delta);
    }

    internal void ApplyDelta(ResourceDef def, float delta)
    {
        var res = this.Resources[def];
        res.ApplyDelta(delta);
    }

    internal override void CopyFrom(EntityComp comp)
    {
        var source = (ResourcesComp)comp;

        foreach (var r in source.Resources.Values)
            this.Add(r.Def);
    }

    internal int GetDeficit(ResourceDef def)
    => this.Resources[def].Deficit;

    internal override GroupBox GetDetailedGui()
    {
        var box = new GroupBox();
        foreach (var r in this.Resources.Values)
            box.AddControlsBottomLeft(r.GetControlBar());
        return box;
    }

    internal override IEnumerable<Control> GetInspectorControls()
    {
        foreach (var r in this.Resources.Values)
            yield return r.GetControlBar();
    }

    internal float GetPercentage(ResourceDef def)
        => this.Resources[def].Percentage;

    internal float? GetPercentageOrDefault(ResourceDef def)
        => this.Resources.TryGetValue(def, out var val) ? val.Percentage : null;

    internal ResourceRuntime GetResource(ResourceDef def)
       => this.Resources[def];

    internal int GetValue(ResourceDef def)
        => this.Resources[def].Value;

    internal override void Load(GameObject parent, SaveTag tag)
    {
        tag.LoadDefWrappers("Resources", this.Resources);
        //this.Resolve();
    }

    internal override void PostMapLoad()
    {
        foreach (var r in this.Resources.Values)
            r.Bind(this.Owner);
    }

    internal override void SaveExtra(SaveTag tag)
    {
        tag.SaveDefWrappers("Resources", this.Resources);
    }

    internal void Sync(ResourceDef def, IDataReader r)
    {
        this.Resources[def].Read(r);
    }

    public void Add(ResourceDef def)
    {
        var res = new ResourceRuntime(def).Bind(this.Owner);
        this.Resources[def] = res;// { Owner = this.Owner };
    }

    public ResourceSnapshot Get(ResourceDef def)
    {
        var res = this.Resources[def];
        return new(def, res.Value, res.Max);
    }
    public ResourceThreshold GetCurrentThreshold(ResourceDef def)
        => this.Resources[def].CurrentThreshold;

    public int GetMax(ResourceDef def)
        => this.Resources[def].Max;
    public float GetThresholdValue(ResourceDef def, int index)
        => this.Resources[def].GetThresholdValue(index);

    public int GetTicksPerRecoverOne(ResourceDef def)
        => this.Resources[def].TicksPerRecoverOne;

    public float? GetValueOrDefault(ResourceDef def)
        => this.Resources.TryGetValue(def, out var val) ? val.Value : null;

    public override void OnHealthBarCreated(GameObject parent, Nameplate plate)
    {
        foreach (var res in this.Resources.Values)
            res.OnHealthBarCreated(parent, plate);
    }

    public override void OnNameplateCreated(GameObject parent, Nameplate plate)
    {
        foreach (var res in this.Resources.Values)
            res.OnNameplateCreated(parent, plate);
    }

    public override void OnTooltipCreated(Control tooltip)
    {
        foreach (var r in this.Resources.Values)
            tooltip.AddControlsBottomLeft(r.GetControlLabel());
    }

    public override void Read(IDataReader reader)
    {
        reader.ReadDefWrappers(this.Resources);
        foreach (var r in this.Resources.Values)
            r.Owner = this.Owner;
    }

    public void SetMax(ResourceDef def, int max)
    {
        var res = this.Resources[def];//.Max = max;
        res.Max = max;
        this.Owner.World?.Events.Post(new ResourceChangedEvent(this.Owner, res));
    }

    public void SetPercentage(ResourceDef def, float percentage)
       => this.Resources[def].Percentage = percentage;

    public void SetTicksPerRecoverOne(ResourceDef def, int value)
    {
        var res = this.Resources[def];
        res.SetTicksPerRecoverOne(value);
        this.Owner.World?.Events.Post(new ResourceChangedEvent(this.Owner, res));
    }

    public void SetValue(ResourceDef def, int value)
    {
        var res = this.Resources[def];
        res.SetValue(value);
        this.Owner.World?.Events.Post(new ResourceChangedEvent(this.Owner, res));
    }

    public override void Tick()
    {
        if (this.Owner.Net?.IsClient ?? true)
            return;
        foreach (var item in this.Resources.Values)
        {
            item.Tick();
            item.Accumulator.Tick(out var delta);
            if (delta != 0)
                ResourcesSystem.RequestApplyDelta(this.Owner, item.Def, delta, null);
        }
    }

    public override string ToString()
    {
        string text = "";
        foreach (var item in this.Resources)
            text += item.ToString() + "\n";
        return text.TrimEnd('\n');
    }

    public EntityResourceView View(ResourceDef def)
        => this.Resources.TryGetValue(def, out _) ? new(this, def) : null;



    public override void Write(IDataWriter writer)
    {
        writer.WriteValues(this.Resources);
    }

    public override EntityCompDef CompDef => EntityCompDefOf.Resources;

    public override string Name { get; } = "Resources";

    public new sealed class Spec(ResourceDef[] defs) : Spec<ResourcesComp>
    {
        public ResourceDef[] Defs = defs;

        protected override void ApplyDefaultsTo(ResourcesComp comp)
        {
            foreach (var def in this.Defs)
                comp.Add(def);
        }
    }
}

//record struct ResourceSnapshot(ResourceDef Def, float Value, float Max)
//{

//}
