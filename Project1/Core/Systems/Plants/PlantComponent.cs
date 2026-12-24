using Microsoft.Xna.Framework;
using Project1.Core.Animations;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Graphics;
using Project1.Core.Loot;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Tools;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;
using System.Collections.Generic;

namespace Project1.Core.Systems.Plants;

public sealed class PlantComponent : EntityComp<PlantComponent.Spec>
{
    const int debugGrowthMod = 100;
    const float HarvestThreshold = .5f;
    const float WiggleAngleMaxDefault = (float)Math.PI / 4f;
    const int WiggleIntensityDefault = 1;
    const int WiggleTickMaxDefault = 40;

    Bone _fruitBone;
    private Sprite _spriteFruit;
    public Growth Growth = new(.05f);
    public ProgressFloat GrowthBody = new(0, 100, 5);
    public ProgressFloat GrowthFruit = new(0, 100, 0);
    int GrowthTick, FruitGrowthTick;
    public int Level;
    ProgressFloat Progress;
    private float WiggleAngleMax;
    int WiggleDirection;
    private int WiggleIntensity;
    private int WiggleTick;
    private readonly int WiggleTickMax = 40;

    public PlantComponent()
    {
        this.Progress = new ProgressFloat();
    }
    public PlantComponent(PlantComponent toCopy)
    {
        this.GrowthBody = new ProgressFloat(toCopy.GrowthBody);
        this.GrowthFruit = new ProgressFloat(toCopy.GrowthFruit);
    }

    public override EntityCompDef CompDef => EntityCompDefOf.Plant;
    float GrowthRate => (this.Owner.Map.Sunlight - .5f) * 2;
    string GrowthTimeSpan
    {
        get
        {
            var ts = TimeSpan.FromMilliseconds(1000 * this.Progress.Value / 60f);
            string fmt = "";
            if (ts.Hours > 0)
                fmt += "%h'h '";
            if (ts.Minutes > 0)
                fmt += "%m'm '";
            if (ts.Seconds > 0)
                fmt += "%s's'";
            return ts.ToString(fmt);
        }
    }
    internal bool IsHarvestable
    {
        get
        {
            var relevantProgress = this.ProducesFruit ? this.GrowthFruit : this.GrowthBody;
            return relevantProgress.IsFinished;
        }
    }
    float Length => this.Species.GrowTicks;
    public override string Name { get; } = "Plant";
    public bool ProducesFruit => this.Species.Growth?.GrowthItemDef == ItemDefOf.Fruit;
    public PlantSpeciesDef Species => this.Owner.Profile as PlantSpeciesDef;

    public void FinishGrowing(GameObject parent)
    {
        this.Growth.Set(parent, this.Growth.Max);
        this.Progress.Value = 0;
    }
    public override void GetClientActions(GameObject parent, List<ContextAction> actions)
    {
        base.GetClientActions(parent, actions);
        actions.Add(new ContextAction("Debug: Grow", () => { return false; }));
    }
    public bool HarvestBy(Actor actor)
    {
        var props = this.Species;
        if (props.Growth is null)
            return false;
        var yield = (int)(this.GrowthFruit.Percentage * props.Growth.MaxYieldHarvest);
        if (yield == 0)
            return false;
        var product = props.Growth.CreateEntity();

        this.Owner.Map.Events.Post(new LootDropEvent([product], this.Owner.Map, this.Owner.Global, this.Owner.Velocity));

        this.ResetFruitGrowth();
        this.Owner.Map.Events.Post(new PlantHarvestedEvent(this.Owner));
        return true;
    }
    public override void OnObjectLoaded(GameObject parent)
    {
        this.Resolve();
    }
    public override void OnTooltipCreated(Control tooltip)
    {
        tooltip.AddControls(new BarImmediate()
        {
            Width = 200,
            Name = "Growth: ",
            Location = tooltip.Controls.BottomLeft,
            Object = this.GrowthBody,
            TextFunc = () => this.GrowthBody.Percentage.ToString("##0%")
        });
    }
    public override void Read(IDataReader r)
    {
        this.GrowthFruit = new ProgressFloat(r);
        this.GrowthBody = new ProgressFloat(r);
        this.FruitGrowthTick = r.ReadInt32();
        this.GrowthTick = r.ReadInt32();
        this.UpdateFruitTexture();
    }
    public void ResetFruitGrowth()
    {
        this.GrowthFruit.Value = 0;
        this.FruitGrowthTick = 0;
        this.Owner.Body.Sprite = Sprite.Load(this.Species.TextureGrowing);
        this.UpdateFruitTexture();
        this.Owner.World.Events.Post(new EntityCompUpdatedEvent(this));
    }
    public void ResetGrowth(GameObject parent)
    {
        this.Progress.Value = this.Progress.Max = this.Length;
    }
    public void SetBodyGrowth(float percentage)
    {
        this.GrowthBody.Percentage = percentage;

    }
    public void SetFruitGrowth(float percentage)
    {
        this.GrowthFruit.Percentage = percentage;
        if (this._fruitBone is not null)
            this._fruitBone.Sprite = this.IsHarvestable ? this._spriteFruit : null;
    }
    public override void Tick()
    {
        var parent = this.Owner;
        var growthRate = this.Species.GrowthRate / debugGrowthMod;
        this.TickWiggle();
        var sunlight = this.Owner.Map.Sunlight;
        if (sunlight <= .5f)
            return;
        float growthStep = GrowthRate;
        if (this.GrowthBody.Percentage >= HarvestThreshold)
        {
            if (this.ProducesFruit)
                if (!this.GrowthFruit.IsFinished)
                {
                    if (this.FruitGrowthTick++ >= growthRate)
                    {
                        this.FruitGrowthTick -= growthRate;
                        var prevPercentage = this.GrowthFruit.Percentage;
                        this.GrowthFruit.Value += growthStep;
                        if (this.IsHarvestable)
                        {
                            if (prevPercentage < HarvestThreshold)
                                parent.Map.Events.Post(new PlantHarvestableEvent(this.Owner));
                            parent.Body.Sprite = Sprite.Load(this.Species.TextureGrown);
                            parent.Body.FindBone(BoneDefOf.PlantFruit).Sprite = Sprite.Load(this.Species.TexturePlantFruitOverlay);
                        }
                    }
                }
        }
        if (this.GrowthBody.IsFinished)
            return;
        if (this.GrowthTick++ >= growthRate)
        {
            this.GrowthTick -= growthRate;
            this.GrowthBody.Value += growthStep;
        }
        return;
    }
    public void UpdateFruitTexture()
    {
        if (!this.Owner.Body.TryFindBone(BoneDefOf.PlantFruit, out var fruitBone))
            return;
        if (this.IsHarvestable)
        {
            this._spriteFruit = this.Species.TexturePlantFruitOverlay is string fruitTexturePath ? Sprite.Load(fruitTexturePath) : null;
            if (_spriteFruit is not null)
                fruitBone.SetSprite(this._spriteFruit);
        }
        else
            fruitBone.SetSprite(null);
    }
    public void Wiggle()
    {
        this.Wiggle(WiggleAngleMaxDefault, WiggleTickMaxDefault, WiggleIntensityDefault);
    }
    public void Wiggle(float angle, int ticks, int speed)
    {
        this.WiggleTick = ticks;
        this.WiggleAngleMax = angle;
        this.WiggleIntensity = speed;
        this.WiggleDirection = (new int[] { -1, 1 })[new Random().Next(2)];
    }
    public void Wiggle(float angle, int ticks)
    {
        var species = (PlantSpeciesDef)this.Owner.Profile;
        this.WiggleTick = ticks;
        this.WiggleAngleMax = angle;
        this.WiggleIntensity = species.StemMaterial.Density;
        this.WiggleDirection = (new int[] { -1, 1 })[new Random().Next(2)];
    }
    public override void Write(IDataWriter w)
    {
        this.GrowthFruit.Write(w);
        this.GrowthBody.Write(w);
        w.Write(this.FruitGrowthTick);
        w.Write(this.GrowthTick);
    }

    internal override void CopyFrom(EntityComp source)
    {
        var plantcomp = source as PlantComponent;
        this.GrowthBody.Value = plantcomp.GrowthBody.Value;
        this.GrowthFruit.Value = plantcomp.GrowthFruit.Value;
    }
    internal override IEnumerable<Control> GetInspectorControls()
    {
        var guisunlight = Label.ParseWrap("Sunlight: ", new Func<string>(() => $"{this.Owner.Map.Sunlight:##0%}"));
        var guigrowth = Label.ParseWrap("Growth rate: ", new Func<string>(() => $"{this.GrowthRate:##0%}"));
        var bargrowth = new BarImmediate(this.GrowthBody) { Color = Color.MediumAquamarine, Name = "Growth: ", TextFunc = () => this.GrowthBody.Percentage.ToString("##0%") };
        var boxBars = new GroupBox().AddControls(bargrowth);

        if (this.Species.ProducesFruit)
            boxBars.AddControlsTopRight(1, new BarImmediate(this.GrowthFruit) { Color = Color.MediumAquamarine, Name = "Fruit: ", TextFunc = () => this.GrowthFruit.Percentage.ToString("##0%") });

        yield return boxBars;
        yield return guisunlight;
        yield return guigrowth;
    }
    internal override IEnumerable<Control> GetTooltipControls()
    {
        yield return new BarImmediate()
        {
            Width = 200,
            Name = "Growth: ",
            Object = this.GrowthBody,
            TextFunc = () => this.GrowthBody.Percentage.ToString("##0%")
        };
    }
    internal override void InitializeOnce()
    {
        if (this.Species is null)
            return;

        var parent = this.Owner;
        var plant = this.Species;
        var hitpoints = parent.GetResource(ResourceDefOf.HitPoints);
        hitpoints.Max = plant.StemMaterial.Density;
        hitpoints.TicksPerRecoverOne = plant.StemHealRate;

        var body = parent.Body;
        body.ScaleFunc = () => .25f + .75f * this.GrowthBody.Percentage;
        body.Sprite = Sprite.Load(this.Species.TextureGrowing);
        if (body.TryFindBone(BoneDefOf.PlantFruit, out this._fruitBone))
            this._fruitBone.Material = this.Species.FruitMaterial;
        this.UpdateFruitTexture();
    }
    internal override void LoadExtra(SaveTag tag)
    {
        tag.TryGetTag("GrowthNew", t => this.GrowthBody = new ProgressFloat(t));
        tag.TryGetTag("FruitGrowth", t => this.GrowthFruit = new ProgressFloat(t));
    }
    internal override void PostMapLoad()
    {
        this.UpdateFruitTexture();
    }
    internal override void PostResolve()
    {
        var body = this.Owner.Body;
        body.ScaleFunc = () => .25f + .75f * this.GrowthBody.Percentage;
        var profile = this.Owner.Profile as PlantSpeciesDef;
    }
    internal override void SaveExtra(SaveTag tag)
    {
        tag.Add(this.GrowthBody.Save("GrowthNew"));
        tag.Add(this.GrowthFruit.Save("FruitGrowth"));
    }
    internal void SetGrowth(float growth, float fruitGrowth)
    {
        this.GrowthBody.Percentage = growth;
        this.GrowthFruit.Percentage = fruitGrowth;
    }
    internal override void SyncRead(GameObject parent, IDataReader r)
    {
        this.Progress.Read(r);
        this.Growth.Set(parent, r.ReadInt32());
    }
    internal override void SyncWrite(IDataWriter w)
    {
        this.Progress.Write(w);
        w.Write(this.Growth.Value);
    }

    private void TickWiggle()
    {
        var parent = this.Owner;
        var t = 1 - this.WiggleTick-- / (float)this.WiggleTickMax;
        if (t >= 1)
            return;
        var currentdepth = (1 - t) * this.WiggleAngleMax;
        var radians = this.WiggleIntensity * t * Math.PI * 2;
        var currentangle = this.WiggleDirection * currentdepth * (float)Math.Sin(radians);
        parent.SpriteComp._Angle = currentangle;
    }

    public enum GrowthStates { Growing, Ready }

    public new class Spec : Spec<PlantComponent>
    {
        public MaterialDef FruitMaterial;
        public GrowthProperties Growth;
        public int GrowthRate = Ticks.PerGameHour; //ticks per 1 growth
        public int GrowTicks;
        public int MaxYieldCutDown;
        public ItemDef ProductCutDown;
        public int StemHealRate;
        public MaterialDef StemMaterial;
        public Sprite TextureFruit;
        public Sprite TextureGrowing;
        public Sprite TextureGrown;
        public Sprite TextureSeeds;
        public ToolUseDef ToolToCut;
        public int YieldThreshold;

        protected override void ApplyDefaultsTo(PlantComponent comp)
        {
            comp.Progress = new ProgressFloat(0, comp.Length, 0);
        }
    }
}