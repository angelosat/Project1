using Microsoft.Xna.Framework.Graphics;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Networking;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Factions;
using Project1.Core.Systems.Ownership;
using Project1.Core.Systems.WorldGen;
using Project1.Core.UI;
using Project1.Core.UI.Hud;
using Project1.Core.World;
using Project1.Core.World.Frontiers;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Project1.Core.Simulation;

public abstract class WorldBase : Inspectable, IEntityProvider
{
    //internal float GroundAirThreshold;

    public string Name { get; set; }
    public override string LabelReadable => this.Name;
    public Random Random { get; set; }
    public virtual float Gravity { get; }
    public int Seed { get; set; }
    public int MaxHeight { get; set;  }
    public virtual SimulationTick CurrentTick { get; set; }
    public virtual TimeSpan Clock { get; }// = TimeSpan.FromHours(12);
    public NetEndpoint Net { get; set; }

    public byte[] SeedArray { get; set; }

    public virtual Block DefaultBlock { get; set; }
    public virtual PopulationManager Population { get; }
    public virtual List<Terraformer> Terraformers { get; set; }

    public T GetTerraformer<T>() where T : Terraformer => this.Terraformers.First(t => t is T) as T;

    public abstract void WriteData(IDataWriter w);

    //public abstract MapCollection GetMaps();
    protected Dictionary<MapId, MapBase> _maps = [];
    public MapBase Get(MapId id) => this._maps[id];
    public ICollection<MapBase> Maps => this._maps.Count > 0 ? this._maps.Values : [];

    public MapBase? MainMap => this.Maps.FirstOrDefault();
    public abstract void Draw(SpriteBatch sb, Camera cam);
    public abstract void Tick();
    public abstract void OnHudCreated(Hud hud);
    public abstract void OnTargetSelected(IUISelection info, ISelectable selection);
    public abstract void OnTargetSelected(SelectionManager info, ISelectable selection);

    public abstract void ResolveReferences();

    internal WorldComp_Ownership Ownership;

    readonly EntityRegistry EntityRegistry;
    public readonly Dictionary<FactionId, Faction> FactionRegistry = [];
    public abstract Faction GetFaction(FactionId id);
    internal readonly List<WorldComp> Comps = [];
    //public IReadOnlyDictionary<EntityRefId, Entity> Entities => this.EntityRegistry;
    public IReadOnlyCollection<Entity> Entities => this.EntityRegistry;
    public ReadOnlyObservableCollection<Entity> EntitiesObservable => this.EntityRegistry.Entities;
    protected WorldBase()
    {
        this.EntityRegistry = new(this);
    }
    internal void RegisterInt(Entity entity)
    {
        this.EntityRegistry.Add(entity);
    }
    //public void Register(Entity entity, bool immediate = false)
    //{
    //    var toRegister = entity.GetSelfAndChildren();
    //    foreach (var e in toRegister)
    //    {
    //        this.EntityRegistry.Add(e);
    //        this.Events.Post(new EntityRegisteredEvent(e, immediate));
    //    }
    //}
    public EntityRefId AllocateRefId(Entity entity)
        => this.EntityRegistry.AllocateId(entity);

    public Entity Resolve(EntityRefId refId)
    {
        if (refId == EntityRefId.Null)
            return null!;
        if (!this.EntityRegistry.TryGetValue(refId, out var obj))
            return null!; // dont throw because return might be null for early snapshots
        return obj;
    }

    public T? ResolveOrNull<T>(EntityRefId refId) where T : Entity
    {
        if (refId == EntityRefId.Null)
            return null;
        return this.Resolve<T>(refId);
    }

    public T Resolve<T>(EntityRefId refId) where T : Entity
    {
        this.EntityRegistry.TryGetValue(refId, out var obj);
        return (T)obj;// as T;
    }

    public IEnumerable<Entity> GetEntities()
    {
        foreach (var o in this.EntityRegistry.Values)
            yield return o;
    }

    public IEnumerable<TEntity> GetEntities<TEntity>() where TEntity : Entity
        =>this.EntityRegistry.Values.OfType<TEntity>();
    
    public IEnumerable<Entity> Resolve(IEnumerable<int> netIds)
        => this.EntityRegistry.GetEntities(netIds);
    
    public IEnumerable<Entity> Resolve(IEnumerable<EntityRefId> netIds)
        => this.EntityRegistry.GetEntities(netIds);
    
    public IEnumerable<T> Resolve<T>(IEnumerable<EntityRefId> netIds) where T : Entity
        => this.EntityRegistry.GetEntities(netIds).OfType<T>();

    public bool TryGetEntity(int netID, out Entity obj)
    {
        if(  this.EntityRegistry.TryGetValue(netID, out var entity))
        {
            obj = entity;
            return true;
        }
        obj = null!;
        return false;
    }
    public bool TryGetEntity<T>(int netID, out T obj) where T : Entity
    {
        if (this.EntityRegistry.TryGetValue(netID, out var entity) && entity is T t)
        {
            obj = t;
            return true;
        }
        obj = null!;
        return false;
    }

    internal void RemoveEntity(int netId)
    {
        this.EntityRegistry.Remove(netId);
    }
    public bool TryDisposeEntity(EntityRefId id)
    {
        var entity = this.Resolve(id);
        if (entity is not null)
            return this.DisposeEntity(entity);
        return false;
    }
    public bool DisposeEntity(Entity entity) => this.DisposeEntity(entity.RefId);
    public virtual bool DisposeEntity(EntityRefId netId)
    {
        if (!this.EntityRegistry.TryGetValue(netId, out Entity? o))
            throw new Exception();

        /// TODO: don't flatten, instead make it recursive. detach each child from it's parent before disposing
        foreach (var obj in o.GetSelfAndChildren().ToList()) /// HACK solidify the list so that children can detach during iteration
        {
            //$"{this.Net} disposing {obj.DebugName} on tick {this.Net.CurrentTick}".ToConsole();
            obj.OnDispose();
            EntitySystem.Detach(obj);
            this.EntityRegistry.Remove(obj.RefId);
            //obj.Detach();
            obj.World = null;
        }
        this.Events.Post(new EntityDisposedEvent(o));
        return true;
    }
    
    public EventBus Events { get; } = new();

    internal SaveTag Save()
    {
        var savetag = new SaveTag(SaveTag.Types.Compound, "World");
        savetag.Add(this.EntityRegistry.Save("Registry"));
        return savetag;
    }
    internal void Load(SaveTag savetag)
    {
        if(savetag.TryGetTag("Registry", out var tag)) this.EntityRegistry.Load(tag);
        
    }
    internal void Write(IDataWriter w)
    {
        this.EntityRegistry.Write(w);
    }
    internal void Read(IDataReader r)
    {
        this.EntityRegistry.Read(r);
    }

    public abstract void PlaceAt(Entity entity, WorldSpacePosition pos);
    public abstract FrontierDef GetFrontierOf(Entity entity);

    MapId NextMapID => ++field;
    internal void AddMap(MapBase map)
    {
        map.World = this;
        map.ID = this.NextMapID;
        this._maps.Add(map.ID, map);
    }
    internal void RemoveMap(MapId mapId)
    {
        this._maps.Remove(mapId);
    }

    internal T GetComp<T>() where T : WorldComp =>
        (T)this.Comps.First(c => c is T);
}

internal record struct MapAttachedToWorldEvent(MapBase Map) : IEventPayload;
