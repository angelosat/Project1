using Project1.Core.Blocks;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Networking.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Simulation;

internal record struct ChunksLoadedEvent : IEventPayload { }

internal record struct CellsInvalidatedEvent(MapBase Map, IEnumerable<IntVec3> Positions) : IEventPayload { }
internal record struct CellsInvalidatedWorldEvent(MapBase Map, IEnumerable<IntVec3> Cells) : IEventPayload { }
internal record struct BlocksEditedEvent(MapBase Map, IEnumerable<SetBlockArgs> Changes) : IEventPayload { }

[NetworkReplicate]
internal record struct MapEditEvent(StaticWorld World,
                                    MapEditContext Context,
                                    MapEditType Type,
                                    MapId MapId,
                                    HashSet<IntVec3> Targets,
                                    BlockDef Block,
                                    MaterialDef Material,
                                    byte Data,
                                    int Variation,
                                    int Orientation)
    : IWorldEvent, ISerializableNewNew<MapEditEvent>
{
    public static MapEditEvent Create(IDataReader r)
        => new()
        {
            Context = (MapEditContext)r.ReadInt32(),
            Type = (MapEditType)r.ReadInt32(),
            MapId = (MapId)r.ReadInt32(),
            Targets = r.ReadListIntVec3().ToHashSet(),
            Block = r.ReadDef<BlockDef>(),
            Material = r.ReadDef<MaterialDef>(),
            Data = r.ReadByte(),
            Variation = r.ReadInt32(),
            Orientation = r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write((int)this.Context)
            .Write((int)this.Type)
            .Write(this.MapId)
            .Write(this.Targets)
            .Write(this.Block)
            .Write(this.Material)
            .Write(this.Data)
            .Write(this.Variation)
            .Write(this.Orientation);
}

[NetworkReplicate(NetworkReplicationMode.Immediate)]
internal record struct MapEditDebugEvent(StaticWorld World,
                                    MapEditContext Context,
                                    MapEditType Type,
                                    MapId MapId,
                                    HashSet<IntVec3> Targets,
                                    BlockDef Block,
                                    MaterialDef Material,
                                    byte Data,
                                    int Variation,
                                    int Orientation)
    : IWorldEvent, ISerializableNewNew<MapEditDebugEvent>
{
    public static MapEditDebugEvent Create(IDataReader r)
        => new()
        {
            Context = (MapEditContext)r.ReadInt32(),
            Type = (MapEditType)r.ReadInt32(),
            MapId = (MapId)r.ReadInt32(),
            Targets = r.ReadListIntVec3().ToHashSet(),
            Block = r.ReadDef<BlockDef>(),
            Material = r.ReadDef<MaterialDef>(),
            Data = r.ReadByte(),
            Variation = r.ReadInt32(),
            Orientation = r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write((int)this.Context)
            .Write((int)this.Type)
            .Write(this.MapId)
            .Write(this.Targets)
            .Write(this.Block)
            .Write(this.Material)
            .Write(this.Data)
            .Write(this.Variation)
            .Write(this.Orientation);
}

[NetworkReplicate]
internal record struct MapModifyEvent(
    StaticWorld World,
    MapEditContext Context,
    MapId MapId,
    HashSet<IntVec3> Targets,
    byte Data) 
    : IWorldEvent, ISerializableNewNew<MapModifyEvent>
{
    public static MapModifyEvent Create(IDataReader r)
        => new() { 
            Context = (MapEditContext)r.ReadInt32(),
            MapId = r.ReadMapId(),
            Targets = r.ReadListIntVec3().ToHashSet(),
            Data = r.ReadByte()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write((int)this.Context)
            .Write(this.MapId)
            .Write(this.Targets)
            .Write(this.Data);
}

internal record struct CellEditEvent(CellQuery Edit) : IEventPayload { }
