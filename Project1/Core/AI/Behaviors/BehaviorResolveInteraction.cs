using Microsoft.Xna.Framework;
using System;
using Project1.Core.Interactions;
using Project1.Core.Entities.Actors;
using Project1.Core.Entities;
using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Framework.Helpers;
using Project1.Core.Systems.Interactions;

namespace Project1.Core.AI.Behaviors
{
    class BehaviorResolveInteraction : Behavior
    {
        readonly int TargetInd;
        readonly TargetIndex CountInd;
        InteractionTarget Target { get => this.TargetGetter?.Invoke() ?? (this.TargetInd != (int)TargetIndex.None ? this.Actor.CurrentPlan.GetTarget(this.TargetInd) : null); set { } }
        Interaction _interaction;
        public InteractionDef InteractionDef;
        public Func<Interaction> InteractionFactory;
        readonly Func<InteractionTarget> TargetGetter;
        Interaction Interaction
        {
            get
            {
                if (this._interaction is null)
                    this._interaction = this.InteractionFactory?.Invoke() ?? ActivatorSafe<Interaction>.CreateInstance(this.InteractionDef.InteractionClass);
                return this._interaction;
            }
            set => this._interaction = value;
        }
        public BehaviorResolveInteraction(TargetIndex targetInd, Interaction interaction) : this((int)targetInd, interaction)
        { }
        public BehaviorResolveInteraction(TargetIndex targetInd, Func<Interaction> interactionFactory) : this((int)targetInd, interactionFactory)
        { }
        public BehaviorResolveInteraction(InteractionDef def, TargetIndex targetInd = TargetIndex.A, TargetIndex countInd = TargetIndex.A)
        {
            this.InteractionDef = def;
            this.TargetInd = (int)targetInd;
            this.CountInd = countInd;
        }
        public BehaviorResolveInteraction(Func<InteractionTarget> targetGetter, Func<Interaction> interactionFactory)
        {
            this.InteractionFactory = interactionFactory;
            this.TargetGetter = targetGetter;
        }
        public BehaviorResolveInteraction(TargetIndex targetInd)
        {
            this.TargetInd = (int)targetInd;
        }
        public BehaviorResolveInteraction()
        {
            this.TargetInd = (int)TargetIndex.A;
            this.CountInd = TargetIndex.A;
        }
        public BehaviorResolveInteraction(int targetInd, Func<Interaction> interactionFactory)
        {
            this.TargetInd = targetInd;
            this.InteractionFactory = interactionFactory;
        }
        public BehaviorResolveInteraction(int targetInd, Interaction interaction)
        {
            this.TargetInd = targetInd;
            this.Interaction = interaction;
        }
        public BehaviorResolveInteraction(InteractionTarget targetArgs, Interaction interaction)
        {
            this.Target = targetArgs;
            this.Interaction = interaction;
        }
        public BehaviorResolveInteraction(Func<Interaction> interactionFactory)
        {
            this.InteractionFactory = interactionFactory;
        }
        public override BehaviorState Tick(Actor actor, AIState state)
        {
            this.Actor = actor;
            if (actor.Velocity != Vector3.Zero)
            {
                var acceleration = actor.GetComponent<MobileComp>().Acceleration;
                if (acceleration != 0)
                    actor.MoveToggle(false);
                return BehaviorState.Running;
            }
            var plan = actor.CurrentPlan;
            var interactiondef = plan.Def.Interaction;
            var target = this.Target;
            int count = this.CountInd == TargetIndex.None ? -1 : plan.GetAmount(this.CountInd);

            //this._interaction ??= actor.Work.Perform(actor.CurrentPlan.Def.Interaction, target, count);
            if (this._interaction is null)
            {
                InteractionSystem.Perform(actor, interactiondef, target, count);
                this._interaction = actor.CurrentInteraction;
            }
            if (this._interaction.IsFinished)
                return BehaviorState.Success;
            return BehaviorState.Running;
        }

        internal override void ObjectLoaded(GameObject parent)
        {
            // TODO: don't replace fresh stored interaction with null, if parent isn't currently interacting? very hacky
            this.Interaction = parent.GetComponent<WorkComponent>().Interaction ?? this.Interaction;
        }
        public override object Clone()
        {
            return new BehaviorResolveInteraction(this.TargetInd, this.InteractionFactory);// this.Interaction.Clone() as Interaction);
        }
    }
}
