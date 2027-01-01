using Microsoft.Xna.Framework;
using Project1.Core.AI.Behaviors;
using Project1.Core.AI.Behaviors.Conversation;
using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.AI.Planners;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Core.Systems.ItemRoles;
using Project1.Core.Systems.Pathing;
using Project1.Core.Systems.Reservations;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.AI;

public sealed class AIState : EventOwner// Inspectable
{
    public ProgressFloat Attention = new();
    public float AttentionDecay = 1;
    public float AttentionDecayDefault = 1;
    public bool Autonomy = true;
    public Dictionary<string, object> Blackboard = [];
    public Dictionary<Actor, ConversationTopic> CommunicationPending = [];
    public Actor ConversationPartner, TradingPartner;
    public PlannerDef? CurrentPlanner;
    public Plan ForcedTask;
    public bool InSync;
    public int JobFindTimer;
    internal Knowledge Knowledge;
    public Vector3? Leash;
    public AILog Log;
    public Queue<InteractionTarget> MoveOrders = new();
    public Actor Owner;
    //public Path? Path;
    private PathingToken? path;

    internal PathingToken? PathingToken
    {
        get => this.path;
        set
        {
            if (this.path == value)
                return;

            this.path?.Dispose();
            this.path = value;
        }
    }
    internal Path? Path
    {
        get  => this.PathingToken?.Path;
        set => this.PathingToken = value == null ? null : throw new System.Exception(); // TODO make InvalidatePath() instead
    }
    internal void InvalidatePath()
    {
        this.PathingToken = null;
    }
    //public PathingSync PathFinder = new();
    //public Dictionary<string, object> Properties = [];
    //public GameObject Talker;
    //public GameObject Target;
    public Queue<Behavior> TaskQueue = [];
    public Stack<Behavior> TaskStack = [];
    public string TaskString = "none";
    //public SortedSet<Threat> Threats = [];

    public AIState(Actor actor)
    {
        this.Owner = actor;
        this.Log = new(actor);
        this.AddChild(this.ItemEvaluation);
        this.AddChild(this.ItemPreferences);
    }

    public IEnumerable<Behavior> AllPlannedTasks => this.TaskStack.Concat(this.TaskQueue);
    public Behavior Behavior => this.TaskStack.Count > 0 ? this.TaskStack.Peek() : (this.TaskQueue.Count > 0 ? this.TaskQueue.Peek() : null);
    public Plan CurrentPlan => this.Behavior?.Plan;
    public bool InCombat { get; internal set; }
    internal ItemEvaluationManager ItemEvaluation => field ??= new(this.Owner);
    public ItemPreferenceManager ItemPreferences => field ??= new(this.Owner);
    protected override MapBase Map => this.Owner.Map;
    public InteractionTarget MoveOrder => this.MoveOrders.Any() ? this.MoveOrders.Peek() : InteractionTarget.Null;
    protected override StaticWorld World => field ??= (StaticWorld)this.Owner.World;

    public void Assign(PlanExecutor bhav, PlannerDef source)
    {
        bhav.Plan.Actor = this.Owner;
        if (bhav.Plan.IsImmediate)
            this.Push(bhav);
        else
            this.Enqueue(bhav);
        this.CurrentPlanner = bhav.Plan.Continuation == PlanContinuationPolicy.Continue ? source : null;
        bhav.Plan.Source = source;
        this.Owner.Map.Events.Post(new ActorPlanAssignedEvent(this.Owner, bhav));
    }
    public static AIState GetState(GameObject entity)
    {
        return entity.GetComponent<AIComp>().State;
    }
    public void Load(SaveTag tag)
    {
        if (tag.TryLoadVector3("Leach", out var leash))
            this.Leash = leash;
        //this.Leash = tag.GetValue<Vector3>("Leash");
        var tagStack = tag["TaskStack"];
        var listStack = tagStack.Value as List<SaveTag>;
        foreach (var t in listStack)
        {
            var tasktag = t["Task"];
            var task = Plan.Load(tasktag);
            var bhavtag = t["Behavior"];
            var bhav = task.CreateBehavior(this.Owner);
            bhav.Plan = task;
            bhav.Load(bhavtag);
            this.TaskStack.Push(bhav);
        }
        var tagQueue = tag["TaskQueue"];
        var listQueue = tagQueue.Value as List<SaveTag>;
        foreach (var t in listQueue)
        {
            var tasktag = t["Task"];
            var task = Plan.Load(tasktag);
            var bhavtag = t["Behavior"];
            var bhav = task.CreateBehavior(this.Owner);
            bhav.Plan = task;
            bhav.Load(bhavtag);
            this.TaskQueue.Enqueue(bhav);
        }

        //tag.TryLoad("Path", out this.Path);

        tag.TryLoadDef("Planner", out this.CurrentPlanner);
        tag.TryGetTag("ItemPreferences", t => this.ItemPreferences.Load(t));
    }
    public void Read(IDataReader r)
    {
        this.ItemPreferences.Read(r); // sync to clients?
    }
    public SaveTag Save(string name)
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        if (this.Leash.HasValue)
            tag.Add(new SaveTag(SaveTag.Types.Vector3, "Leash", this.Leash));
        var tagStack = new SaveTag(SaveTag.Types.List, "TaskStack", SaveTag.Types.Compound);
        foreach (var bhav in this.TaskStack)
        {
            var tupleTag = new SaveTag(SaveTag.Types.Compound);
            tupleTag.Add(bhav.Plan.Save("Task"));
            var bhavtag = bhav.Save("Behavior");
            tupleTag.Add(bhavtag);
            tagStack.Add(tupleTag);
        }
        tag.Add(tagStack);
        var tagQueue = new SaveTag(SaveTag.Types.List, "TaskQueue", SaveTag.Types.Compound);
        foreach (var bhav in this.TaskQueue)
        {
            var tupleTag = new SaveTag(SaveTag.Types.Compound);
            tupleTag.Add(bhav.Plan.Save("Task"));
            var bhavtag = bhav.Save("Behavior");
            tupleTag.Add(bhavtag);
            tagQueue.Add(tupleTag);
        }
        tag.Add(tagQueue);

        //this.Path.TrySave(tag, "Path");
        this.ItemPreferences.Save(tag, "ItemPreferences");
        if (this.CurrentPlanner is not null)
            tag.Save("Planner", this.CurrentPlanner);
        return tag;
    }
    public void Tick()
    {
        this.ItemPreferences.Tick();
    }
    public override string ToString()
    {
        return this.CurrentPlan != null ? "Task: " + this.CurrentPlan.ToString() : this.TaskString;
    }
    public bool TryAssign(Plan task, PlannerDef source)
    {
        var bhav = task.CreateBehavior(this.Owner);
        if (!bhav.CommitReservations())
        {
            //this.Owner.Unreserve();
            ReservationSystem.Unreserve(this.Owner, task);
            return false;
        }
        this.Assign(bhav, source);
        return true;
    }
    
    public void Write(IDataWriter w)
    {
        this.ItemPreferences.Write(w); // sync to clients?
    }

    internal void AddMoveOrder(InteractionTarget target, bool enqueue)
    {
        this.Owner.EndCurrentTask();
        if (!enqueue)
            this.MoveOrders.Clear();
        this.MoveOrders.Enqueue(target);
    }
    internal void ForceTask(Plan task)
    {
        this.ForcedTask = task;
    }
    internal void Generate(GameObject npc, Random random)
    {
    }
    internal T1 GetBlackboardValue<T1>(string p)
    {
        return (T1)this.Blackboard[p];
    }
    internal T1 GetBlackboardValueOrDefault<T1>(string p, T1 defValue)
    {
        if (this.Blackboard.ContainsKey(p))
            return (T1)this.Blackboard[p];
        else return defValue;
    }
    /// <summary>
    /// TODO: very hacky, find better way
    /// </summary>
    /// <param name="parent"></param>
    internal void MapLoaded(Actor parent)
    {
        var targets = from v in this.Blackboard.Values
                      where v is InteractionTarget
                      select v as InteractionTarget;
        /// i dont need this anymore after phasing to targetargs lazily resolving entity id and passing the provider (client or server) at targetargs initialization
        this.CurrentPlan?.MapLoaded(parent);
        this.Behavior?.Actor = parent;
    }
    internal bool NextPlan()
    {
        this.Behavior?.CleanUp();
        if (this.TaskStack.Count > 0)
        {
            this.TaskStack.Pop();
            if (this.TaskStack.Count > 0)
                this.Owner.Map.Events.Post(new ActorPlanAssignedEvent(this.Owner, this.TaskStack.Peek()));

            return true;
        }
        else if (this.TaskQueue.Count > 0)
        {
            this.TaskQueue.Dequeue();
            if (this.TaskQueue.Count > 0)
                this.Owner.Map.Events.Post(new ActorPlanAssignedEvent(this.Owner, this.TaskQueue.Peek()));

            return true;
        }
        this.Owner.Map.Events.Post(new ActorPlanAssignedEvent(this.Owner, null));
        return false;
    }
    internal void ObjectLoaded(GameObject parent)
    {
        this.Behavior?.Plan.ObjectLoaded(parent);
        this.Behavior?.ObjectLoaded(parent);
    }
    internal void Reset()
    {
        this.Path = null;
        this.TaskQueue.Clear();
        this.TaskStack.Clear();
        this.Owner.Map.Events.Post(new ActorPlanAssignedEvent(this.Owner, null));

    }

    private void Enqueue(PlanExecutor bhav)
    {
        this.TaskQueue.Enqueue(bhav);
    }
    private void Push(PlanExecutor bhav)
    {
        this.TaskStack.Push(bhav);
    }
}
