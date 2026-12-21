using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Simulation;
using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.Systems.ItemRoles;

internal sealed class ItemEvaluationManager : EventOwner
{

    readonly Queue<EntityRefId> PendingItemQueue = [];

    readonly HashSet<EntityRefId> QueuedItems = [];
    public Actor Actor;

    public ItemEvaluationManager(Actor actor)
    {
        this.Actor = actor;
    }

    //private void OnEntitySpawned(EntitySpawnedEvent e)
    //{
    //    this.TryEnqueue(e.Entity);
    //}

    Entity Resolve(EntityRefId id)
        => this.Actor.World.Resolve(id);

    private void ScanMap()
    {
        foreach (var i in this.Map.Entities)
            this.TryEnqueue(i);
    }

    protected override void OnAttachedToMapInt()
    {
        this.ScanMap();
    }

    protected override void OnDespawnInt(MapBase oldMap)
    {
        this.PendingItemQueue.Clear();
        this.QueuedItems.Clear();
    }

    protected override MapBase Map => this.Actor.Map;

    protected override StaticWorld World => field ??= (StaticWorld)this.Actor.World;

    internal bool TryEnqueue(Entity item)
    {
        //if (this.Actor.AI.State.Knowledge.TryQuery(item, out _))
        //{
        //    $"{this.Actor} tried to enqueue already known item {item}".ToConsole();
        //    return false;
        //}
        if (this.Actor.AI.State.Knowledge.TryQueryNew(item, out _))
        {
            $"{this.Actor} tried to enqueue already known item {item}".ToConsole();
            return false;
        }
        if (this.QueuedItems.Contains(item.RefId))
            return false;
        if (!this.QueuedItems.Add(item.RefId))
            return false;
        this.PendingItemQueue.Enqueue(item.RefId);
        return true;
    }

    internal bool IsScanning => this.PendingItemQueue.Count > 0;

    //internal override EventHandlerDeclarations MapEventHandlers => field ??= new(
    //    new EventRegistration<EntitySpawnedEvent>(OnEntitySpawned)
    //    );

    public Entity? Dequeue()
    {
        if (this.PendingItemQueue.Count == 0)
            return null;
        var refId = this.PendingItemQueue.Dequeue();
        this.QueuedItems.Remove(refId);
        var entity = this.Resolve(refId);
        return entity;
    }
}
