using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Project1.Core.AI.Behaviors.NodeTypes
{
    public enum BehaviorState { Running, Success, Fail }

    public abstract class Behavior : ICloneable
    {
        public Actor Actor;
        readonly List<Func<BehaviorState>> EndConditions = [];
        public string Label;
        public Plan Plan; //putting this to the base behavior class temporarily to migrate to a new plan executor behavior

        readonly List<Action> PreTickActions = [];

        //public virtual string Status => $"{this}";
        public virtual string Name { get; } = string.Empty;

        public void AddEndCondition(Func<BehaviorState> cond)
        {
            this.EndConditions.Add(cond);
        }
        
        public virtual void CleanUp() { }
        public abstract object Clone();
        protected virtual BehaviorState? ResolveBeforeErrors(Actor actor, AIState state)
            => null;
        public Behavior FailOn(Func<bool> cond)
        {
            this.AddEndCondition(() =>
            {
                //if (cond())
                //    return BehaviorState.Fail;
                //return BehaviorState.Running;
                return cond() ? BehaviorState.Fail : BehaviorState.Running;
            });
            return this;
        }
        public Behavior FailOnInvalidInteraction(Actor actor, Plan plan) //FailOnInvalidInteraction()
        {
            var ctx = plan.Def.Interaction.CreateContext(actor, plan.TargetA, plan.AmountA);
            return this.FailOn(() => !plan.Def.Interaction.Worker.CanPerform(ctx));
        }
        public virtual bool HasFailedOrEnded()
        {
            if (this.EndConditions.Count == 0)
                return false;
            foreach (var cond in this.EndConditions)
            {
                var result = cond();
                if (result == BehaviorState.Success || result == BehaviorState.Fail)
                    return true;
            }
            return false;
        }
       
        public virtual void Read(IDataReader r)
        {

        }
        public abstract BehaviorState Tick(Actor actor, AIState state);
        public virtual (BehaviorState result, Behavior source) TickNew(Actor actor, AIState state) => throw new NotImplementedException();
        public virtual void Write(IDataWriter w)
        {

        }

        protected virtual void AddSaveData(SaveTag tag) { }
        protected virtual IEnumerable<string> Errors() { yield break; }
        protected virtual bool ShouldAbort() => false;
        protected virtual bool ShouldFinish() => true;

        internal virtual void AttachTo(Actor owner) => this.Actor = owner;
        internal virtual void Load(SaveTag tag)
        {
        }
        internal virtual void LoadBlackboard(SaveTag tag, Dictionary<string, object> blackboard) { }
        internal virtual void MapLoaded(Actor parent)
        {

        }
        internal virtual void ObjectLoaded(GameObject parent)
        {

        }
        internal virtual void ReadBlackboard(BinaryReader r, Dictionary<string, object> blackboard) { }
        internal SaveTag Save(string name = "")
        {
            var tag = new SaveTag(SaveTag.Types.Compound, name);
            tag.Add(new SaveTag(SaveTag.Types.String, "Type", this.GetType().FullName));
            this.AddSaveData(tag);
            return tag;
        }
        internal virtual SaveTag SaveBlackboard(string name, Dictionary<string, object> blackboard) { return null; }
        //internal virtual BehaviorTickResult TickNewNew(Actor actor, AIState state)
        ////=> new(this.Tick(actor, state), [], this);
        //{
        //    var errors = this.Errors().ToList();
        //    if (errors.Count > 0)
        //        "asdasd".ToConsole();
        //    return new(errors.Count == 0 ? this.Tick(actor, state) : BehaviorState.Fail, errors, this);
        //}
        internal virtual BehaviorTickResult TickNewNew(Actor actor, AIState state)
        {
            var resolved = this.ResolveBeforeErrors(actor, state);

            if (resolved is BehaviorState result)
                return new(result, [], this);

            var errors = this.Errors().ToList();

            if (errors.Count > 0)
                "asdasd".ToConsole();

            return new(
                errors.Count == 0 ? this.Tick(actor, state) : BehaviorState.Fail,
                errors,
                this);
        }
        internal virtual BehaviorTickResult TickNewNewInt(Actor parent, AIState state) => throw new NotImplementedException();
        internal virtual void WriteBlackboard(BinaryWriter w, Dictionary<string, object> blackboard) { }
    }

    internal record struct BehaviorTickResult(BehaviorState State, List<string> Errors, Behavior Source);
}

