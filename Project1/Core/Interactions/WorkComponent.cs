using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Screens;
using Project1.Core.Systems.Interactions;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.Interactions;

public class WorkComponent : EntityComp
{
    public override EntityCompDef CompDef => EntityCompDefOf.Work;
    public new class Spec : Spec<WorkComponent> { }
    public override string Name { get; } = "Work";
    public Interaction? Interaction { get; set; }
    public InteractionTarget Target { get; set; }

    public void Interrupt(bool success = false)
    {
        if (this.Interaction == null)
            return;
        if(this.Owner.Net.IsClient)
            $"{this.Owner.Net} interrupt".ToConsole();
        this.Interaction.Interrupt(success);
    }
    internal void OnAnimationHook()
    {
        this.Interaction.OnAnimationHook();
    }
    internal void OnToolContact()
    {
        InteractionSystem.OnMainHandContact(this.Interaction);
        //this.Interaction.OnMainHandContact();
    }
    public Interaction Perform(InteractionDef taskDef, InteractionTarget target, int count = -1)
    {
        var interaction = taskDef.Create(this.Owner as Actor, target, count);
        this.Start(interaction);
        //this.Owner.Map.Events.Post(new InteractionStartedEvent(this.Owner as Actor, taskDef, target));
        return interaction;
    }
    public void Start(Interaction task)
    {
        ArgumentNullException.ThrowIfNull(task);
        var parent = this.Owner as Actor;
        this.Interrupt();
        this.Interaction = task;
        this.Target = task.Target;
        parent.FaceTowards(this.Target);
    }

    public void End(bool success = false)
    {
        this.Interrupt(success);
    }

    public override void Tick()
    {
        if (this.Interaction == null)
            return;

        this.Interaction.Tick();

        if (this.Interaction.State == Interaction.States.Running)
            return;

        if(this.Interaction.State == Interaction.States.Finished)
            Stop();
    }

    public void Stop()
    {
        if (this.Interaction is null)
            return;
        this.Interaction.StopAnimation();
        this.Interaction = null;
        this.Target = null;
        this.Owner.LastMap.Events.Post<InteractionStoppedEvent>(new(this.Owner as Actor));
    }

    public override void DrawUI(SpriteBatch sb, MapView view)
    {
        if (this.Interaction == null)
            return;
        this.Interaction.DrawUI(sb, view);
    }

    public override void Write(IDataWriter w)
    {
        var isInteracting = (this.Interaction != null);
        w.Write(isInteracting);
        if (!isInteracting)
            return;
        this.Target.Write(w);
        w.Write(this.Interaction.Def);
        this.Interaction.Write(w);
    }
    public override void Read(IDataReader r)
    {
        var isinteracting = r.ReadBoolean();
        if (!isinteracting)
            return;
        this.Target = InteractionTarget.Read(this.Owner.World, r);
        var interactionDef = r.ReadDef<InteractionDef>();
        var interaction = interactionDef.Create(this.Owner as Actor, this.Target);
        interaction.Read(r);
        this.Interaction = interaction;
    }
    internal override void SaveExtra(SaveTag tag)
    {
        var isInteracting = (this.Interaction != null);
        tag.Add(isInteracting.Save("IsInteracting"));
        if (!isInteracting)
            return;
        tag.Add(this.Target.Save("Target"));
        tag.Add(this.Interaction.SaveAs("Interaction"));
    }
    internal override void LoadExtra(SaveTag save)
    {
        if (!save.TryGetTagValueOrDefault("IsInteracting", out bool isInteracting))
            return;
        if (!isInteracting)
            return;
        this.Target = new InteractionTarget(save["Target"]);
        var interactionTag = save["Interaction"];
        var inter = Interaction.Load(interactionTag);
        this.Interaction = inter;
    }
    public override void OnObjectSynced(GameObject parent)
    {
        this.OnObjectLoaded(parent);
    }
    internal override void OnMapLoaded(GameObject parent)
    {
        this.Target?.InitializeProvider(parent.Map.World);
    }
}
