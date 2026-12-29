using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Animations;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Screens;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Interactions;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;

namespace Project1.Core.Interactions;

public enum SkillIncreaseType { OnWorkApplied, OnFinish }

public sealed class Interaction : Inspectable
{
    public static readonly float DefaultRange = (float)Math.Sqrt(2);

    public Func<Vector3> BarPosition;
    public Func<float> BarProgress;
    public InteractionContext Context;
    int CrossFadeAnimationLength;
    public float CurrentTick;
    public InteractionDef Def;
    public readonly ProgressInt Progress = new(100);
    public RunningTypes RunningType = RunningTypes.Once;
    float TotalWorkApplied;

    // TODO: i need a method that returns satisfaction score based on ai entity's state
    //static readonly Dictionary<Need.Types, float> _needSatisfaction = new();
    //public Dictionary<Need.Types, float> NeedSatisfaction => field ??= new();
    public Interaction()
    {
    }

    internal Actor Actor => this.Context.Actor;
    public AnimationDef AnimationDef => this.Def.Animation;// = AnimationDefOf.Work;
    Animation CachedAnimation => field ??= this.Actor.SpriteComp.GetAnimation(this.AnimationDef);// = new(AnimationDef.Work);
    public bool IsFinished => this.State == States.Finished || this.State == States.Failed;
    public override string LabelReadable => this.Name;
    public float Length { get; set; }
    public string Name { get; set; }
    //public float ProgressPercentage => this.Def.Controller?.GetProgressBarPercentage(this) ?? this.Progress.Percentage;
    public float ProgressPercentage => this.Def.Worker.Controller.GetProgressBarPercentage(this);
    public float Seconds { get; set; }
    public States State { get; private set; } = States.Unstarted;
    internal InteractionTarget Target => this.Context.Target;
    public string Verb { get; set; }
    float WorkDifficulty { get; } = 1;

    public void DrawProgressBar(Func<Vector3> position, Func<float> progress, Func<string> label)
    {
        this.BarPosition = position;
        this.BarProgress = progress;
    }
    public void DrawUI(SpriteBatch sb, MapView view)
    {
        BarImmediate.Draw(
            sb,
            view,
            this.Actor.Global,
            this.Def.Worker.GetLabel(this),
            this.Def.Worker.Controller.GetProgressBarPercentage(this),
            view.Zoom * .2f,
            this.Def.ProgressBarColor
            );
    }
    public void Finish(bool? success)
    {
        this.State = this.AnimationDef is not null ? States.Finishing : States.Finished;
        this.StopAnimation();
        if (!success.HasValue)
            return;
        if (success.Value)
            this.Def.Worker.OnSuccess(this);
        else
            this.Def.Worker.OnFailure(this);
    }

    internal void Stop()
    {
        this.State = this.AnimationDef is not null ? States.Finishing : States.Finished;
        this.StopAnimation();
    }

    public string GetCompletedText(Actor actor, InteractionTarget target)
    {
        return this.Name + ": " + target.ToString();
    }
    public void GetTooltip(Control tooltip)
    {
        var panel = new PanelLabeled("Interact") { AutoSize = true, Location = tooltip.Controls.BottomLeft };
        panel.AddControls(new Label(this.Name + (this.Length > 0 ? TimeSpan.FromMilliseconds(this.Length).TotalSeconds.ToString(" #0.##s") : "")) { Location = panel.BottomLeft }); //this.Length.ToString("#0.##s")
        tooltip.AddControls(panel);
    }
    [Obsolete]
    public void Interrupt(bool success)
    {
        this.State = States.Finishing;
        this.StopAnimation();
    }
    public static Interaction Load(SaveTag tag)
    {
        var name = (string)tag["Name"].Value;
        var inter = Activator.CreateInstance(Type.GetType(name)) as Interaction;
        tag.TryGetTagValue<int>("State", t => inter.State = (States)t);
        tag.TryGetTagValueOrDefault("Progress", out inter.CurrentTick);
        return inter;
    }
    public void Read(IDataReader r)
    {
        this.CurrentTick = r.ReadSingle();
        this.State = (States)r.ReadInt32();
    }
    public SaveTag SaveAs(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        tag.Add(this.GetType().FullName.Save("Name"));
        tag.Add(((int)this.State).Save("State"));
        tag.Add(this.CurrentTick.Save("Progress"));
        return tag;
    }
    public void Start()
    {
        this.Def.Worker.OnStart(this);
        if (this.AnimationDef is not null)
        {
            //this._cachedAnimation =
            this.Actor.SpriteComp.CrossFade(this.AnimationDef, false, 40);
            // TODO maybe instead of a magic crossfade number, crossfade until the second keyframe
            if (this.AnimationDef == AnimationDefOf.Tool) // HACK
            {
                this.CalculateWork(out _, out _, out var speed);
                this.SetNextSwingSpeed(speed);
            }
        }
    }
    public void Tick()
    {
        if (this.State == States.Finished)
            return;
        if (this.State == States.Finishing) // TODO: maybe check for failed state too?
        {
            // this randomly threw by interaction ToggleDoor because _cachedAnimation was null
            if (this.CachedAnimation.State == AnimationStates.Removed)
                this.State = States.Finished;
            return;
        }
        //if (this.State == States.Unstarted)
        //{
        //    this.Start();
        //    this.State = States.Running;
        //    return; // give one tick buffer for insteractions that finish instantly to have a chance to be ticked on clients
        //}
        if (this.State == States.Unstarted)
        {
            this.Start();

            if (this.State == States.Unstarted)
                this.State = States.Running;

            return;
        }

        if (this.Actor.Net.IsServer)
        {
            if (this.Def.Worker.HasFailed(this))
            {
                //InteractionSystem.Finish(this.Actor, false);
                InteractionSystem.Fail(this.Actor);
                return;
            }
            if (this.Def.Worker.HasSucceeded(this) ||
                this.Def.Worker.Controller.IsFinished(this))
            {
                InteractionSystem.Succeed(this.Actor);
                return;
            }
        }
        else
        {
            if (this.Def.Worker.Controller.IsFinished(this))
                return;
        }
        this.Def.Worker.Controller.Tick(this);

        // timed interactions can progress on client for presentation/feedback, but they can't finish
        //this.Progress.ApplyWorkDelta(this.Def.BaseIncrement);

        //if (this.Actor.Net.IsServer)
        //    this.Def.Worker.OnTick(this);
    }
    public override string ToString()
    => $"{this.Def.LabelReadable}";
    public void Write(IDataWriter w)
    {
        w.Write(this.CurrentTick);
        w.Write((int)this.State);
    }

    internal void AddWork(int v)
    {
        this.Actor.Map.Events.Post(new InteractionProgressEvent(this.Actor, v));
        this.Def.Worker.Controller.AddWorkFromToolSwing(this, v);
        this.Def.Worker.OnWorkAdded(this, v);
    }
    internal void OnAnimationHook()
    {
        this.Def.Worker.OnAnimationHook(this);
    }
    internal void OnMainHandContact()
    {
        if (this.Actor.Net.IsClient)
            return;
        if (!this.CanPerform())
        {
            this.Fail();
            return;
        }

        var actor = this.Actor;
        this.CalculateWork(out var tool, out var work, out var speed);
        work = (int)WorkSystem.GetFinalWorkAmount(this.Actor, this.Def.ToolUse);
        if (this.WillFinish(work) && !this.CanFinish())
        {
            this.Fail();
            return;
        }
        var skill = this.Context.Skill;
        this.AddWork(work);
        this.DegradeTool();
        this.TotalWorkApplied += work;

        this.SetNextSwingSpeed(speed);
        if (skill is not null)
        {
            if (this.Def.SkillIncrease == SkillIncreaseType.OnWorkApplied)
                SkillSystem.SkillUp(actor, skill, work);

            var energyConsumption = this.GetEnergyConsumption();// work, actor.Skills[skill].Level);

            // "transfer" energy from stamina to strength
            actor.Attributes.ApplyDelta(AttributeDefOf.Strength, energyConsumption);
            ResourcesSystem.RequestApplyDelta(actor, ResourceDefOf.Stamina, -energyConsumption, null);
        }
        // i moved the multiplication with the stamina threshold to inside the workspeed stat formula

        if (!this.Progress.IsFinished)
            return;

        if (skill is not null && this.Def.SkillIncrease == SkillIncreaseType.OnFinish)
            SkillSystem.SkillUp(actor, skill, (int)this.TotalWorkApplied);
    }
    internal void SetNextSwingSpeed(float speed)
    {
        this.CachedAnimation.Speed = speed;
        this.Actor.Map.Events.Post(new InteractionNextSwingSpeedEvent(this.Actor, speed));
    }
    internal void StopAnimation()
    {
        if (this.AnimationDef is not null)
            this.CachedAnimation.FadeOutAndRemove();// -.01f);
    }

    float CalculateNextSwingSpeed()
    {
        var toolUse = this.Def.ToolUse;
        var actor = this.Actor;
        if (actor[GearSlotDefOf.Mainhand] is not Entity tool)
            return 1;
        var comp = tool.GetComponent<ToolComp>();
        var toolspeed = InteractionResolverDefOf.WorkSpeed.Worker.Resolve(actor);

        var skill = actor.Skills[toolUse.Skill];
        var skillMult = skill.Level / 100f;
        toolspeed /= toolspeed * (1 + skillMult);

        return toolspeed;
    }
    void CalculateWork(out Entity equippedTool, out int workamount, out float speed)
    {
        var actor = this.Actor;
        if (this.Actor[GearSlotDefOf.Mainhand] is not Entity tool ||
            this.Def.ToolUse is not ToolUseDef toolUse)
        {
            workamount = 10;// 100; //60;// 
            speed = 1;
            equippedTool = null;
            return;
        }

        equippedTool = tool;
        var comp = tool.GetComponent<ToolComp>();
        var total = comp.GetWorkValue(toolUse) ?? 1;
        var skill = this.Actor.Skills[toolUse.Skill];
        var skillMult = skill.Level / 100f;
        total *= 1 + skillMult;

        total = Math.Max(1, total / this.WorkDifficulty);

        var toolspeed = 1f;// + tool?.Stats[StatDefOf.ItemSpeed] ?? 0;
        toolspeed /= 1 + skillMult;

        workamount = (int)total;
        workamount = (int)WorkSystem.GetFinalWorkAmount(actor, this.Def.ToolUse);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(workamount, 0);
        speed = toolspeed;
    }
    int CalculateWorkAmount()
    {
        var toolUse = this.Def.ToolUse;
        if (this.Actor[GearSlotDefOf.Mainhand] is not Entity tool)
            return 1;
        var comp = tool.GetComponent<ToolComp>();
        var total = comp.GetWorkValue(toolUse) ?? 1;

        var skill = this.Actor.Skills[toolUse.Skill];
        var skillMult = skill.Level / 100f;
        total *= skillMult;

        total = Math.Max(1, total / this.WorkDifficulty);

        return (int)total;
    }
    bool CanFinish() => this.Def.Worker.CanFinish(this.Context);
    bool CanPerform() => this.Def.Worker.CanPerform(this.Context);
    private void DegradeTool()
    {
        var tool = this.Actor[GearSlotDefOf.Mainhand];
        if (tool is null)
            return;
        ResourcesSystem.RequestApplyDelta(tool, ResourceDefOf.Durability, -1, this.Actor);
    }
    void Fail()
    {
        this.CachedAnimation.FadeOutAndRemove();
        this.State = States.Failed;
    }
    float GetEnergyConsumption()//float workAmount, int skillLevel)
    {
        var toolWeight = this.Actor[GearSlotDefOf.Mainhand]?.TotalWeight ?? 1;
        var strength = this.Actor[AttributeDefOf.Strength];
        var fromToolWeight = //10 * 
            toolWeight / (toolWeight + strength);
        return fromToolWeight;
    }
    bool WillFinish(int amount) => this.Def.Worker.WillFinish(this.Context, amount);

    public enum RunningTypes { Once, Continuous }
    public enum States { Unstarted, Running, Failed, Succeeded, Finishing, Finished }
    //public SkillAwardMomentType SkillAwardMoment;
}

