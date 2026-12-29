using Microsoft.Xna.Framework;
using Project1.Core.Animations;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;
using Project1.Framework.Helpers;
using System;

namespace Project1.Core.Interactions
{
    public enum InteractionRange
    {
        Touching,        // actor just needs to be adjacent
        Exact,           // actor must occupy the exact tile
        Any,             // actor can be anywhere “reasonable”
        InteractionSpot, // actor must reach a special spot (counter, workstation)
        None             // actor can be anywhere
    }
    public class InteractionDef : Def
    {
        public int BaseIncrement; 
        public readonly Type InteractionClass;
        public readonly InteractionWorker Worker;
        public AnimationDef Animation;
        //public IInteractionController Controller;
        public SkillDef Skill;
        public ToolUseDef ToolUse;
        public InteractionRange Range = InteractionRange.Touching;
        public Color ProgressBarColor = Color.Orange;
        public SkillIncreaseType SkillIncrease;
        public InteractionDef(string name, Type workerType) : base(name)
        {
            this.InteractionClass = typeof(Interaction);
            this.Worker = ActivatorSafe<InteractionWorker>.CreateInstance(workerType ?? typeof(InteractionWorker));
        }
        //public InteractionDef(string name, Type workerType) : this(name, workerType)
        //{
        //    //this.Controller = progressController;
        //}

        public Interaction Create(Actor actor, InteractionTarget target, int count = -1)
        {
            var interaction = ActivatorSafe<Interaction>.CreateInstance(this.InteractionClass);
            interaction.Def = this;
            interaction.Context = this.CreateContext(actor, target, count);
            //interaction.Initialize();
            return interaction;
        }

        internal InteractionContext CreateContext(Actor actor, InteractionTarget target, int count)
        {
            return this.Worker.CreateContext(actor, target, count);
        }
    }
}
