using Microsoft.Xna.Framework;
using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Blocks;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Interfaces;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Project1.Core;

public sealed class InteractionTarget
    : Inspectable, ITooltippable, IContextable, ISelectable, ILabeled, ISerializableNewNew<InteractionTarget>
{
    static readonly public InteractionTarget Null = new();

    EntityRefId _entityID = EntityRefId.Null;
    Vector3 _global;
    MapId _mapID = MapId.Null;
    Entity? _resolvedEntity;
    GameObjectSlot _Slot;
    Block BlockCached;
    public BlockEntity BlockEntity;
    int ContainerID, SlotID;
    string ContainerName;
    public Vector2 Direction;
    public Vector3 Face;
    EntityRefId ParentID;
    public Vector3 Precise;
    public WorldBase World;

    InteractionTarget() { }
    //public InteractionTarget(BlockEntity blockEntity)
    //{
    //    this.BlockEntity = blockEntity;
    //    this.Type = TargetType.BlockEntity;
    //}
    public InteractionTarget(BlockEntity blockEntity)
    {
        this.BlockEntity = blockEntity;
        this.Type = TargetType.BlockEntity;
        this.Global = blockEntity.OriginGlobal;
        this.Map = blockEntity.Map;
        this.World = blockEntity.Map.World;
    }

    public InteractionTarget(Entity obj)
    {
        this.Type = TargetType.Entity;
        this.EntityID = obj.RefId;
        this._resolvedEntity = obj;
        this.World = obj.World;
        // struct assignments
        this._global = Vector3.Zero;
        this.Face = Vector3.Zero;
        this.Precise = Vector3.Zero;
        this.Direction = Vector2.Zero;
        this.ParentID = -1;
        this.ContainerID = -1;
        this._Slot = null;
        this.SlotID = -1;
        this.ContainerName = "";
    }
    public InteractionTarget(EntityRefId entityID)
    {
        this.Type = TargetType.Entity;
        this.EntityID = entityID;
    }
    public InteractionTarget(WorldBase world, EntityRefId entityID)
    {
        this.World = world;
        this.Type = TargetType.Entity;
        this.EntityID = entityID;
    }
    public InteractionTarget(Entity obj, Vector3 face)
    {
        this.Type = TargetType.Entity;
        this.EntityID = obj.RefId;
        this.Global = obj.Global;
        this._resolvedEntity = obj;
        this.World = obj.World;

    }
    public InteractionTarget(MapBase map, Vector3 global)
    {
        this.Map = map;
        this.MapID = map.ID;
        this.World = map.World;
        this.Type = TargetType.Cell;
        this.Global = global;
    }
    public InteractionTarget(MapBase map, Vector3 global, Vector3 face, Vector3 precise)
    {
        this.Type = TargetType.Cell;
        this.Map = map;
        this.Global = global;
        this.Face = face;
        this.Precise = precise;
        this.World = map.World;
    }
    public InteractionTarget(MapId mapid, Vector3 global, Vector3 face, Vector3 precise)
    {
        this.Type = TargetType.Cell;
        this._mapID = mapid;
        this.Global = global;
        this.Face = face;
        this.Precise = precise;
    }
    public InteractionTarget(WorldBase world, GameObjectSlot slot)
    {
        this.World = world;
        this.Type = TargetType.Slot;
        this.Slot = slot;
    }
    public InteractionTarget(GameObjectSlot slot)
    {
        this.World = slot.Owner.World;
        this.Type = TargetType.Slot;
        this.Slot = slot;
    }
    public InteractionTarget(Vector2 direction)
    {
        this.Type = TargetType.Direction;
        this.Direction = direction;
    }
    [Obsolete("world object will eventually not have a singular map field")]
    public InteractionTarget(MapBase map, Vector3 global, GameObjectSlot slot)
    {
        this.World = map.World;
        this.Map = map;
        if (slot == null)
            throw new Exception();
        this.Type = TargetType.BlockEntitySlot;
        this.Global = global;
        this.ContainerName = slot.ContainerNew.Name;
        this.SlotID = slot.ID;
    }
    public InteractionTarget(SaveTag tag)
    {
        this.Load(tag);
    }
    public InteractionTarget(WorldBase world, SaveTag tag)
    {
        this.World = world;

        this.Load(tag);
    }
    public InteractionTarget(MapBase map, SaveTag tag)
    {
        this.World = map.World;
        this.Load(tag);
    }

    public Block Block => this.BlockCached ??= this.Type == TargetType.Cell ? this.Map.GetBlock(this.Global) : null;
    public BlockEntity BlockEntityOld => this.Type == TargetType.Cell ? this.Map.GetBlockEntity(this.Global) : null;
    public int? CellIndex => field ??= this.Global.ToCell().ToCellIndex();
    public Chunk Chunk => field ??= (this.Type == TargetType.Cell ? this.Map.GetChunk(this.Global.ToCell()) : throw new Exception());
    public Entity? Entity => this._resolvedEntity ??= this.World?.Resolve(this.EntityID);
    public EntityRefId EntityID
    {
        get => this._entityID;
        set
        {
            this._entityID = value;
            this._resolvedEntity = null;
        }
    }
    //public void GetQuickButtons(SelectionManager info)
    //{
    //    switch (this.Type)
    //    {
    //        case TargetType.Entity:
    //            this.Object.GetQuickButtons(info);
    //            break;
    //        case TargetType.Cell:
    //            this.Block.GetQuickButtons(info, this.Map, this.Global);
    //            this.Map.GetQuickButtons((name, guiType) =>
    //                    info.AddTabAction(name, () => UIManager.ToggleUnique(guiType, this)), this.Global);
    //            break;
    //        case TargetType.BlockEntity:
    //            this.BlockEntity.GetQuickButtons(
    //                (name, guiType) => 
    //                    info.AddTabAction(name, () => UIManager.ToggleUnique(guiType, new TargetArgs(this.Map, this.BlockEntity.OriginGlobal))), 
    //                this.Map, 
    //                this.Global);
    //            break;
    //        default:
    //            return;
    //    }
    //}
    public bool Exists
    {
        get
        {
            return this.Type switch
            {
                TargetType.Entity => this.Object != null && this.Object.Exists,
                //TargetType.Position => this.Block != BlockDefOf.Air, /// I WANT TO BE ABLE TO SELECT AIR BLOCKS IN SOME CASES
                _ => true//throw new Exception(),
            };
        }
    }
    /// <summary>
    ///  TODO turn to IntVec3
    /// </summary>
    public Vector3 FaceGlobal
    {
        get
        {
            return this.Global + this.Face;
        }
    }
    public Vector3 FinalGlobal
    {
        get
        {
            return this.FaceGlobal + this.Precise;
        }
    }
    public Vector3 Global
    {
        get
        {
            if (this.Type == TargetType.Slot)
                if (this.Slot.Object != null)
                    return this.Slot.Object.Global;
            if (this.Type == TargetType.Entity)
                return this.Object.Global;
            return this._global;
        }
        set => this._global = value;
    }
    public bool HasObject { get { return this.Object != null; } }
    public bool IsForbidden => this.Type == TargetType.Entity && this.Object.IsForbidden;
    public bool IsResolved => this.World is not null;
    public override string LabelReadable
    {
        get
        {
            return this.Type switch
            {
                TargetType.Entity => this.Object.DebugName,
                TargetType.Cell => this.Map.GetBlock(this.Global).Name,
                TargetType.Slot => this.Slot.ToString(),
                _ => this.Type.ToString(),
            };
        }
    }
    public MapBase? Map
    {
        get
        {
            return this.Type switch
            {
                TargetType.Entity => this._resolvedEntity?.Map,
                TargetType.Cell => field ??= this.World.Get(this._mapID),
                TargetType.BlockEntity => field ??= this.World.Get(this._mapID),
                _ => null
            };
        }
        set
        {
            this._mapID = value?.ID ?? 0;
        }
    }
    public MapId MapID
    {
        get => this._mapID;
        set
        {
            this._mapID = value;
        }
    }
    public string Name
    {
        get
        {
            return this.Type switch
            {
                TargetType.Entity => this.Object.Name,
                TargetType.Cell => this.Block.GetName(this.Map, this.Global),
                TargetType.BlockEntity => this.BlockEntity.Name,
                _ => "",
            };
        }
    }
    public RegionNode Node => this.Map.Regions.GetNodeAt(this.Global);
    public Entity Object
    {
        get
        {
            if (this.Type == TargetType.Entity)
            {
                if (this.EntityID == -1)
                    throw new Exception();
                if (this._resolvedEntity == null)
                    this._resolvedEntity = this.World.Resolve(this.EntityID);
            }

            else if (this.Type == TargetType.Slot || this.Type == TargetType.BlockEntitySlot)
            {
                if (this._resolvedEntity == null)
                    this._resolvedEntity = this.Slot.Object;
            }
            return this._resolvedEntity;
        }
    }
    public Region Region => this.Node?.Region;
    public RegionRoom RegionRoom => this.Region?.Room;
    public GameObjectSlot Slot
    {
        get
        {
            if (this._Slot != null)
            {
                return this._Slot;
            }
            switch (this.Type)
            {
                case TargetType.Slot:
                    GameObject parent = this.World.Resolve(this.ParentID);
                    return parent.GetChild(this.ContainerID, this.SlotID);

                case TargetType.BlockEntitySlot:
                    var blockentity = this.Map.GetBlockEntity(this.Global);
                    return blockentity.GetChild(this.ContainerName, this.SlotID);

                default:
                    return null;
            }
        }
        set { this._Slot = value; }
    }
    public Color? TooltipColor => this.Entity?.TooltipColor;
    public TargetType Type { get; private set; }

    public static InteractionTarget Create(IDataReader r)
    {
        var type = (TargetType)r.ReadInt32();
        return type switch
        {
            TargetType.Null => InteractionTarget.Null,
            TargetType.Entity => new InteractionTarget(r.ReadEntityRefId()),
            TargetType.Cell => new InteractionTarget(r.ReadMapId(), r.ReadVector3(), r.ReadVector3(), r.ReadVector3()),
            TargetType.Slot => throw new NotImplementedException(),
            TargetType.BlockEntitySlot => throw new NotImplementedException(),
            TargetType.Direction => new InteractionTarget(r.ReadVector2()),
            TargetType.BlockEntity => throw new NotImplementedException(),
            _ => throw new UnreachableException("Invalid target type " + type.ToString()),
        };
    }
    public override bool Equals(object obj)
    {
        if (obj is not InteractionTarget o) return false;
        if (this.Type != o.Type) return false;

        return this.Type switch
        {
            TargetType.Entity => this.EntityID == o.EntityID,
            TargetType.BlockEntity => this.BlockEntity.OriginGlobal == o.BlockEntity.OriginGlobal,
            TargetType.Cell => this.Global == o.Global,
            TargetType.Direction => this.Direction == o.Direction,
            _ => false
        };
    }
    public void GetContextActions(GameObject playerEntity, ContextArgs a)
    {
        switch (this.Type)
        {
            case TargetType.Entity:
                this.Object.GetContextActions(playerEntity, a);
                break;

            case TargetType.Cell:
                var block = this.Map.GetBlock(this.Global);
                block.GetContextActions(playerEntity, this.Global, a);
                // check if block is part of any town designations such as stockpiles or fields, and add corresponding actions
                this.Map.Town.GetContextActions(playerEntity, this.Global, a);
                break;

            default:
                break;
        }
    }
    public T GetEntity<T>() where T : GameObject
    {
        return this.Object as T;
    }
    public override int GetHashCode() =>
    this.Type switch
    {
        TargetType.Entity => HashCode.Combine((int)this.Type, this.EntityID),
        TargetType.BlockEntity => HashCode.Combine((int)this.Type, this.BlockEntity.OriginGlobal.X, this.BlockEntity.OriginGlobal.Y, this.BlockEntity.OriginGlobal.Z),
        TargetType.Cell => HashCode.Combine((int)this.Type, this.Global.X, this.Global.Y, this.Global.Z),
        TargetType.Direction => HashCode.Combine((int)this.Type, this.Direction.X, this.Direction.Y),
        _ => (int)this.Type
    };
    //public void GetSelectionInfo(IUISelection info)
    //{
    //    switch (this.Type)
    //    {
    //        case TargetType.Entity:
    //            this.Object.GetSelectionInfo(info);
    //            break;
    //        case TargetType.Cell:
    //            //this.Block.GetSelectionInfo(info, this.Map, this.Global);
    //            this.Cell.GetSelectionInfo(info, this.Map, this.Global);
    //            break;
    //        default:
    //            return;
    //    }
    //    this.Map.OnTargetSelected(info, this);
    //}
    public IEnumerable<Control> GetInspectorControls()
    {
        var box = new GroupBox();
        switch (this.Type)
        {
            case TargetType.Entity:
                //this.Object.GetSelectionInfo(info);
                foreach (var ctrl in this.Object.GetInspectorControls())
                    yield return ctrl;
                break;

            case TargetType.Cell:
                throw new NotImplementedException();
                //foreach (var ctrl in this.Cell.GetSelectionInfo())
                //    yield return ctrl;
                break;

            case TargetType.BlockEntity:
                //this.BlockEntity.GetSelectionInfo(box);
                foreach (var ctrl in this.BlockEntity.GetInspectorControls())
                    yield return ctrl;
                break;

            default:
                yield break;
        }
        //box.AlignTopToBottom();
        //info.AddInfo(box);
        //this.Map!.OnTargetSelected(info, this);
    }
    public IEnumerable<(string label, Type type)> GetInspectorTabs()
    {
        switch (this.Type)
        {
            case TargetType.Entity:
                throw new Exception();

            case TargetType.Cell:
                foreach (var i in this.Block.GetSelectionTabs())
                    yield return i;
                break;

            default:
                yield break;
        }
        foreach (var i in this.Map.GetSelectionTabs())
            yield return i;
    }
    public IEnumerable<IconButton> GetMiniButtons()
    {
        yield break;
    }
    public IEnumerable<Control> GetSelectionDetails()
    {
        switch (this.Type)
        {
            case TargetType.Entity:
                foreach (var i in this.Object.GetSelectionDetails())
                    yield return i;
                break;
            case TargetType.Cell:
                yield break;
            default:
                yield break;
        }
    }
    public IEnumerable<Control> GetTooltipControls()
    {
        switch (this.Type)
        {
            case TargetType.Entity:
                if (this.Object is not null)
                    foreach (var ctrl in this.Object.GetTooltipControls())
                        yield return ctrl;
                break;

            case TargetType.Cell:
                var viewport = Ingame.MainView;
                //viewport.Map.GetBlock(this.Global).GetTooltip(tooltip, viewport, this.Global, this.Face);
                foreach (var c in viewport.Map.GetBlock(this.Global).GetTooltipControls(viewport, this.Global, this.Face))
                    yield return c;
                break;

            default: break;
        }
        foreach (var c in this.Map.Town.GetTooltipControls(this))
            yield return c;
    }
    public void InitializeProvider(WorldBase world)
    {
        if (this.World is not null)
            throw new Exception();
        this.World = world;
    }
    public bool IsEqual(InteractionTarget target)
    {
        if (this.Type != target.Type)
            return false;
        if (this.Type == TargetType.Entity && this.Object != null && this.Object == target.Object)
            return true;
        if (this.Type == TargetType.BlockEntity && this.BlockEntity != null && this.BlockEntity == target.BlockEntity)
            return true;
        else if (this.Type == TargetType.Cell && this.Global == target.Global
            && this.Face == target.Face) // newly added
            return true;
        return false;
    }
    public bool IsEqualFace(InteractionTarget target)
    {
        if (this.Type != target.Type)
            return false;
        if (this.Type == TargetType.Entity && this.Object != null && this.Object == target.Object)
            return true;
        else if (this.Type == TargetType.Cell && this.Global == target.Global && this.Face == target.Face)
            return true;
        return false;
    }
    public void Load(SaveTag tag)
    {
        this.Type = (TargetType)tag.GetValue<int>("Type");
        int mapid;
        switch (this.Type)
        {
            case TargetType.Entity:
                this.EntityID = tag.GetValue<int>("InstanceID");
                break;

            case TargetType.Cell:
                this._mapID = tag.TryGetTagValueOut<int>("MapId", out mapid) ? mapid : 1; // HACK
                this.Global = tag.GetValue<Vector3>("Global");
                this.Face = tag.GetValue<Vector3>("Face");
                this.Precise = tag.GetValue<Vector3>("Precise");
                break;

            case TargetType.Slot:
                int parentID = tag.GetValue<int>("ParentID");
                int slotID = tag.GetValue<int>("SlotID");
                int containerID = tag.GetValue<int>("ContainerID");
                this.ParentID = parentID;
                this.SlotID = slotID;
                this.ContainerID = containerID;
                break;

            case TargetType.Direction:
                var dir3d = tag.GetValue<Vector3>("Direction");
                this.Direction = new Vector2(dir3d.X, dir3d.Y);
                break;

            case TargetType.BlockEntitySlot:
                this._mapID = tag.TryGetTagValueOut<int>("MapId", out mapid) ? mapid : 1; // HACK
                this.Global = tag.GetValue<Vector3>("Global");
                var containerName = tag.GetValue<string>("ContainerName");
                var slotid = tag.GetValue<int>("SlotID");
                this.ContainerName = containerName;
                this.SlotID = slotid;
                break;
        }
    }
    //public TargetArgs Write(IDataWriter w)
    //{
    //    w.Write((int)this.Type);
    //    switch (this.Type)
    //    {
    //        case TargetType.Slot:
    //            w.Write(this.Slot.Owner.RefId);
    //            w.Write(this.Slot.ID);
    //            w.Write(this.Slot.ContainerNew.ID);
    //            return this;
    //        case TargetType.Cell:
    //            w.Write(this._mapID);
    //            w.Write(this.Global);
    //            w.Write(this.Face);
    //            w.Write(this.Precise);
    //            return this;
    //        case TargetType.Entity:
    //            w.Write(this.EntityID);
    //            return this;
    //        case TargetType.Direction:
    //            w.Write(this.Direction);
    //            return this;
    //        case TargetType.BlockEntitySlot:
    //            w.Write(this._mapID);
    //            w.Write(this.Global);
    //            w.Write(this.Slot.ContainerNew.Name);
    //            w.Write(this.Slot.ID);
    //            return this;
    //        //case TargetType.BlockEntity:
    //        //    w.Write(this.BlockEntity.CellsOccupied.First());
    //        //    return this;
    //        default:
    //            return this;
    //    }
    //}
    static public InteractionTarget Read(WorldBase world, IDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(world);
        TargetType type = (TargetType)reader.ReadInt32();
        switch (type)
        {
            case TargetType.Null:
                return InteractionTarget.Null;

            case TargetType.Entity:
                int netID = reader.ReadInt32();
                return new InteractionTarget(world, netID);

            case TargetType.Cell:
                var mapCell = world.Get(reader.ReadMapId());
                return new InteractionTarget(mapCell, reader.ReadVector3(), reader.ReadVector3(), reader.ReadVector3());

            case TargetType.Slot:
                var parent = world.Resolve(reader.ReadEntityRefId());
                byte slotID = reader.ReadByte();
                int containerID = reader.ReadInt32();
                var slot = parent.GetChild(containerID, slotID);
                return new InteractionTarget(world, slot);

            case TargetType.BlockEntitySlot:
                var mapBe = world.Get(reader.ReadMapId());
                var vector3 = reader.ReadVector3();
                var blockentity = mapBe!.GetBlockEntity(vector3);
                var containerName = reader.ReadString();
                var slotid = reader.ReadByte();
                var s = blockentity.GetChild(containerName, slotid);
                return new InteractionTarget(mapBe, vector3, s);

            case TargetType.Direction:
                return new InteractionTarget(reader.ReadVector2());

            //case TargetType.BlockEntity:
            //    var global = reader.ReadIntVec3();
            //    var blockentity = 


            default:
                throw new Exception("Invalid target type " + type.ToString());
        }
    }
    public void ResolveReferences(MapBase map)
    {
        this.World = map.World;

    }
    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name, this.SaveAsList());
        return tag;
    }
    public List<SaveTag> SaveAsList()
    {
        var tag = new List<SaveTag>();
        tag.Add(new SaveTag(SaveTag.Types.Int, "Type", (int)this.Type));
        switch (this.Type)
        {
            case TargetType.Slot:
                tag.Add(new SaveTag(SaveTag.Types.Int, "ParentID", this.Slot.Owner.RefId));
                tag.Add(new SaveTag(SaveTag.Types.Int, "SlotID", this.Slot.ID));
                tag.Add(new SaveTag(SaveTag.Types.Int, "ContainerID", this.Slot.ContainerNew.ID));
                break;

            case TargetType.Cell:
                tag.Add(new SaveTag(SaveTag.Types.Int, "MapId", (int)this._mapID));
                tag.Add(new SaveTag(SaveTag.Types.Vector3, "Global", this.Global));
                tag.Add(new SaveTag(SaveTag.Types.Vector3, "Face", this.Face));
                tag.Add(new SaveTag(SaveTag.Types.Vector3, "Precise", this.Precise));
                break;

            case TargetType.Entity:
                tag.Add(new SaveTag(SaveTag.Types.Int, "InstanceID", (int)this.EntityID));
                break;

            case TargetType.Direction:
                tag.Add(new SaveTag(SaveTag.Types.Vector3, "Direction", new Vector3(this.Direction, 0)));
                break;

            case TargetType.BlockEntitySlot:
                tag.Add(new SaveTag(SaveTag.Types.Int, "MapId", (int)this._mapID));
                tag.Add(new SaveTag(SaveTag.Types.Vector3, "Global", this.Global));
                tag.Add(new SaveTag(SaveTag.Types.String, "ContainerName", this.Slot.ContainerNew.Name));
                tag.Add(new SaveTag(SaveTag.Types.Int, "SlotID", this.Slot.ID));
                break;

            default:
                break;

        }
        return tag;
    }
    public override string ToString()
    {
        return this.Type switch
        {
            TargetType.Entity => this.Object.DebugName,
            TargetType.Cell => this.FinalGlobal.ToString(),
            TargetType.Slot => this.Slot.ToString(),
            _ => this.Type.ToString(),
        };
    }
    public bool TryGetBlockEntity(out BlockEntity blockEntity) => this.Map.TryGetBlockEntity(this.Global, out blockEntity);
    //public Cell Cell => this.Map.GetCell(this.Global);
    public InteractionTarget Write(BinaryWriter w)
    {
        w.Write((int)this.Type);
        switch (this.Type)
        {
            case TargetType.Slot:

                w.Write(this.Slot.Owner.RefId);
                w.Write(this.Slot.ID);
                w.Write(this.Slot.ContainerNew.ID);
                return this;

            case TargetType.Cell:
                w.Write(this._mapID);
                w.Write(this.Global);
                w.Write(this.Face);
                w.Write(this.Precise);
                return this;

            case TargetType.Entity:

                w.Write(this.EntityID);
                return this;

            case TargetType.Direction:
                w.Write(this.Direction);
                return this;

            case TargetType.BlockEntitySlot:
                w.Write(this.Global);
                w.Write(this.Slot.ContainerNew.Name);
                w.Write(this.Slot.ID);
                return this;

            default:
                return this;
        }
    }
    //IDataWriter ISerializableNewNew<TargetArgs>.Write(IDataWriter w)
    public IDataWriter Write(IDataWriter w)
    {
        w.Write((int)this.Type);
        switch (this.Type)
        {
            case TargetType.Slot:

                w.Write(this.Slot.Owner.RefId);
                w.Write(this.Slot.ID);
                w.Write(this.Slot.ContainerNew.ID);
                return w;

            case TargetType.Cell:
                w.Write(this._mapID);
                w.Write(this.Global);
                w.Write(this.Face);
                w.Write(this.Precise);
                return w;

            case TargetType.Entity:

                w.Write(this.EntityID);
                return w;

            case TargetType.Direction:
                w.Write(this.Direction);
                return w;

            case TargetType.BlockEntitySlot:
                w.Write(this._mapID);
                w.Write(this.Global);
                w.Write(this.Slot.ContainerNew.Name);
                w.Write(this.Slot.ID);
                return w;

            default:
                return w;
        }
    }

    internal T GetBlockEntity<T>() where T : BlockEntity => this.Map.GetBlockEntity(this.Global) as T;
    internal BlockEntity GetBlockEntity() => this.Map.GetBlockEntity(this.Global);
    internal ContextAction GetContextActivate(GameObject playerEntity)
    {
        switch (this.Type)
        {
            case TargetType.Entity:
                return this.Object.GetContextActivate(playerEntity);

            case TargetType.Cell:
                var block = this.Map.GetBlock(this.Global);
                return block.GetContextActivate(playerEntity, this.Global);

            default:
                return null;
        }
    }
    internal void GetContextAll(GameObject playerEntity, ContextArgs args)
    {
        var list = new ContextAction[]{
            this.GetContextRB(playerEntity),
            this.GetContextActivate(playerEntity)
        };
        args.Actions.AddRange(list.Where(i => i != null));
    }
    internal ContextAction GetContextRB(GameObject playerEntity)
    {
        switch (this.Type)
        {
            case TargetType.Entity:
                return this.Object.GetContextRB(playerEntity);

            case TargetType.Cell:
                var block = this.Map.GetBlock(this.Global);
                return block.GetContextRB(playerEntity, this.Global);

            default:
                return null;
        }
    }

    //public static implicit operator Entity(InteractionTarget b) => b.Object;
    //public static implicit operator Actor(InteractionTarget b) => b.Object as Actor;
    public static implicit operator InteractionTarget(Entity obj) => new(obj);
    public static implicit operator InteractionTarget((MapBase map, Vector3 global) location)
         => new(location.map, location.global);
}
