using Project1.Core.Blocks;
using Project1.Core.Entities.Actors;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Input;
using Project1.Core.Networking;
using Project1.Core.Rendering;
using Project1.Core.Simulation;
using Project1.Core.Towns;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Project1.Core.Rooms;

public sealed class RoomManager : TownComp
{
    int RoomIDSequence;

    readonly Dictionary<int, Room> Rooms = [];

    readonly HashSet<Room> ScheduledForValidation = [];

    readonly Queue<Room> ToValidate = [];

    bool Valid = true;

    public RoomManager(Town town)
    {
        this.Town = town;
        town.Map.Events.ListenTo<BlocksChangedEvent>(this.HandleBlocksChangedEvent);

    }

    void AddRoomInt(Room room)
    {
        this.Rooms.Add(room.ID, room);
    }

    int GetNextRoomID()
    {
        return this.RoomIDSequence++;
    }

    void Handle(IntVec3 global)
    {
        var map = this.Map;
        var block = map.GetBlock(global);
        if (!block.IsRoomBorder)
        {
            if (this.TryGetRoomAt(global, out var existing))
                this.ScheduleValidation(existing);
            else
                this.TryConnectRoomsAtNew(global);
        }
        else
        {
            if (this.TryGetRoomAt(global, out var existing))
            {
                if (this.TryRemovePosition(existing, global, out var newRooms))
                {
                    this.ScheduleValidation(existing);

                    foreach (var newRoom in newRooms)
                    {
                        this.AddRoom(newRoom);
                        this.ScheduleValidation(newRoom);
                    }
                }
                else if (existing.Interior.Count == 0)
                {
                    this.RemoveRoom(existing);
                }
                else
                {
                    this.ScheduleValidation(existing);
                }

                return;
            }
            else if (this.GetRoomBorderAt(global) is Room existingBorder)
            {
                /// added this check here because the same room is detected twice when adding a door (which calls blockchanged for the 2 blocks that are part of the door)
            }
            else // the changed position wasn't part of a room, so no room has been split. check adjacent cells for newly formed rooms
            {
                for (int i = 0; i < IntVec3.AdjacentIntVec3.Length; i++)
                {
                    var n = global + IntVec3.AdjacentIntVec3[i];
                    if (this.TryCreateRoom(n) is Room newRoom)
                    {
                        this.AddRoom(newRoom);
                        this.ScheduleValidation(newRoom);
                    }
                }
            }
        }
    }

    void HandleBlocksChangedEvent(BlocksChangedEvent e)
    {
        foreach (var cell in e.Changes.Select(c => c.Global))
            this.Handle(cell);
        this.Validate();
    }

    void ReconstructRooms()
    {
        foreach (var r in this.Rooms.Values)
        {
            var start = r.Anchor;
            var result = FloodFill.FloodFillRegion(
                this.Map,
                start,
                //(cell, pos) => !cell.IsRoomBorder);
                (cell, pos) => !this.Map.GetBlock(pos).IsRoomBorder);
            if (!result.IsEnclosed ||
                result.Interior.Count == 0 ||
                !result.Interior.Contains(start))
            {
                throw new InvalidOperationException(
                    $"Failed to reconstruct room {r.ID} at {start}. " +
                    $"Touched map edge: {result.TouchedMapEdge}, " +
                    $"Touched above height: {result.TouchedAboveHeight}.");
            }

            r.Interior = result.Interior;
            //$"[CLIENT] {r} reconstructed".ToConsole();
        }
    }

    private void ScanMap()
    {
        var map = this.Map as StaticMap;
        if (map.Net?.IsClient ?? false)
            return;
        HashSet<IntVec3> handled = [];
        var size = map.Size.Blocks;
        var maxh = MapBase.MaxHeight;
        this.Rooms.Clear();
        var sw = Stopwatch.StartNew();
        int diagnosticCount = 0;
        foreach (var chunk in map.ActiveChunks.Values)
        {
            for (int i = 0; i < chunk.Cells.Length; i++)
            {
                var cell = chunk.Cells[i];
                var local = Chunk.GetLocalFromIndex(i);
                var global = local.ToGlobal(chunk);
                if (handled.Contains(global))
                    continue;
                if (cell.IsRoomBorder)
                    continue;

                var result = FloodFill.FloodFillRegion(map, global, (cell, pos) => !cell.IsRoomBorder);
                if (global == new IntVec3(12, 16, 60))
                {
                    foreach (var offset in IntVec3.AdjacentIntVec3)
                    {
                        var n = global + offset;
                        bool exists = map.TryGetCell(n, out var neighborCell);

                        bool aboveHeight = exists && map.IsAboveHeightMap(n);
                        bool roomBorder = exists && neighborCell.IsRoomBorder;

                        ($"[RoomScan] Neighbor: {n}, Exists: {exists}, " +
                        $"Handled: {result.Handled.Contains(n)}, " +
                        $"AboveHeight: {aboveHeight}, RoomBorder: {roomBorder}").ToConsole();
                    }
                }
                // Always mark handled
                handled.UnionWith(result.Handled);
                if (!result.IsEnclosed)
                    continue;

                var newRoom = new Room(map, result.Interior) { Anchor = global };
                this.AddRoom(newRoom);
                $"Room found (interior: {result.Interior.Count} enclosed: {result.IsEnclosed})".ToConsole();
                this.ScheduleValidation(newRoom);
            }
        }
        sw.Stop();
        $"[{this.Map.Net}] {this.Rooms.Count} rooms found in {sw.ElapsedMilliseconds} ms".ToConsole();
    }

    private void ScanMapDense()
    {
        var map = this.Map as StaticMap;
        if (map.Net?.IsClient ?? false)
            return;

        this.Rooms.Clear();

        var sw = Stopwatch.StartNew();

        const int chunkSize = Chunk.Size;
        int chunkVolume = chunkSize * chunkSize * MapBase.MaxHeight;
        int maxHeight = MapBase.MaxHeight;

        // Snapshot active chunks and assign each one an index.
        var chunks = map.ActiveChunks.ToArray();

        Dictionary<int, int> chunkIndices = new(chunks.Length);
        byte[][] visited = new byte[chunks.Length][];
        int[][] componentVisited = new int[chunks.Length][];

        for (int i = 0; i < chunks.Length; i++)
        {
            chunkIndices.Add(chunks[i].Key, i);
            visited[i] = new byte[chunkVolume];
            componentVisited[i] = new int[chunkVolume];
        }

        // Reused for every connected component.
        // Also serves as the BFS queue.
        List<int> component = [];
        int componentId = 0;
        int diagnosticCount = 0;
        int totalComponents = 0;
        int enclosedComponents = 0;
        int roomsCreated = 0;
        for (int chunkIndex = 0; chunkIndex < chunks.Length; chunkIndex++)
        {
            var chunk = chunks[chunkIndex].Value;

            for (int i = 0; i < chunk.Cells.Length; i++)
            {
                if (visited[chunkIndex][i] != 0)
                    continue;

                var cell = chunk.Cells[i];

                //if (cell.IsRoomBorder)
                if (chunk.GetBlock(i).IsRoomBorder)
                        continue;

                component.Clear();
                component.Add(chunkIndex * chunkVolume + i);
                var origin = new IntVec3(
                    chunk.Start.X + (i & 15),
                    chunk.Start.Y + ((i >> 4) & 15),
                    i >> 8);
                visited[chunkIndex][i] = 1;
                componentVisited[chunkIndex][i] = ++componentId;

                bool touchedMapEdge = false;
                bool touchedAboveHeight = false;

                // Process the component using the list as a queue.
                for (int cursor = 0; cursor < component.Count; cursor++)
                {
                    int current = component[cursor];

                    int currentChunkIndex = current / chunkVolume;
                    int currentCellIndex = current % chunkVolume;

                    var currentChunk = chunks[currentChunkIndex].Value;

                    int x = currentChunk.Start.X + (currentCellIndex & 15);
                    int y = currentChunk.Start.Y + ((currentCellIndex >> 4) & 15);
                    int z = currentCellIndex >> 8;

                    for (int direction = 0; direction < IntVec3.AdjacentIntVec3.Length; direction++)
                    {
                        var offset = IntVec3.AdjacentIntVec3[direction];

                        int nx = x + offset.X;
                        int ny = y + offset.Y;
                        int nz = z + offset.Z;
                        
                        // Outside the vertical map bounds.
                        if (nz < 0 || nz >= maxHeight)
                        {
                            touchedMapEdge = true;
                            continue;
                        }

                        // Find the neighboring chunk.
                        int key = MapBase.GetChunkKey(nx >> 4, ny >> 4);

                        if (!chunkIndices.TryGetValue(key, out int neighborChunkIndex))
                        {
                            touchedMapEdge = true;
                            continue;
                        }

                        int localX = nx & 15;
                        int localY = ny & 15;

                        int neighborCellIndex =
                            (nz << 8) | (localY << 4) | localX;

                        if (componentVisited[neighborChunkIndex][neighborCellIndex] == componentId)
                            continue;

                        // Mark locally so this component doesn't process the neighbor again.
                        componentVisited[neighborChunkIndex][neighborCellIndex] = componentId;

                        // Mark globally so the outer scan doesn't start another component here.
                        visited[neighborChunkIndex][neighborCellIndex] = 1;

                        var neighborChunk = chunks[neighborChunkIndex].Value;
                        var neighborCell = neighborChunk.Cells[neighborCellIndex];

                        if (neighborChunk.IsAboveHeightMap(localX, localY, nz))
                        {
                            touchedAboveHeight = true;
                            continue;
                        }

                        //if (neighborCell.IsRoomBorder)
                        if (neighborChunk.GetBlock(neighborCellIndex).IsRoomBorder)
                                continue;

                        component.Add(
                            neighborChunkIndex * chunkVolume + neighborCellIndex);
                    }
                }
                totalComponents++;

                bool enclosed = !touchedMapEdge && !touchedAboveHeight;

                if (enclosed)
                    enclosedComponents++;

                //if (enclosed && roomsCreated < 20)
                //{
                //    //int currentChunkIndex = component[0] / chunkVolume;
                //    //int currentCellIndex = component[0] % chunkVolume;
                //    //var startChunk = chunks[currentChunkIndex].Value;

                //    //var start = new IntVec3(
                //    //    startChunk.Start.X + (currentCellIndex & 15),
                //    //    startChunk.Start.Y + ((currentCellIndex >> 4) & 15),
                //    //    currentCellIndex >> 8);

                //    //$"[RoomScanDense] ENCLOSED Start: {start}, Interior: {component.Count}".ToConsole();
                //}
                
                if (touchedMapEdge || touchedAboveHeight)
                    continue;

                // Only enclosed components need a room collection.
                HashSet<IntVec3> interior = new(component.Count);

                foreach (int position in component)
                {
                    int positionChunkIndex = position / chunkVolume;
                    int positionCellIndex = position % chunkVolume;

                    var positionChunk = chunks[positionChunkIndex].Value;

                    int px = positionChunk.Start.X + (positionCellIndex & 15);
                    int py = positionChunk.Start.Y + ((positionCellIndex >> 4) & 15);
                    int pz = positionCellIndex >> 8;

                    interior.Add(new IntVec3(px, py, pz));
                }

                var newRoom = new Room(map, interior, new HashSet<IntVec3>()) { Anchor = origin };

                this.AddRoom(newRoom);
                this.ScheduleValidation(newRoom);

                roomsCreated++;
            }
        }

        sw.Stop();
        //($"[RoomScanDense] Components: {totalComponents}, " +
        //$"Enclosed: {enclosedComponents}, Rooms created: {roomsCreated}").ToConsole();
        //$"[{this.Map.Net}] {this.Rooms.Count} rooms found in {sw.ElapsedMilliseconds} ms".ToConsole();
    }

    private void ScheduleValidation(Room room)
    {
        if (this.ScheduledForValidation.Add(room))
            this.ToValidate.Enqueue(room);
    }
    
    private void TryConnectRoomsAtNew(IntVec3 global)
    {
        var adjGlobals = global.GetAdjacentLazy();
        var adjRooms = adjGlobals.Select(this.GetRoomAt);
        var nrooms = adjRooms.OfType<Room>().Distinct().ToArray();

        //if (adjGlobals.Any(g =>
        //    this.Map.GetCell(g) is Cell cell &&
        //    !cell.IsRoomBorder &&
        //    this.GetRoomAt(g) is null))
        if (adjGlobals.Any(g =>
            this.Map.TryGetAllInt(g, out var chunk, out var index) &&
            //this.Map.GetCell(g) is Cell cell &&
            //!cell.IsRoomBorder &&
            chunk.GetBlockDef(index).Block.IsRoomBorder &&
            this.GetRoomAt(g) is null))
        {
            foreach (var room in nrooms)
                this.RemoveRoom(room);

            return;
        }

        if (nrooms.Length == 0)
        {
            var newRoom = new Room(this, [global]) { Anchor = global };
            this.AddRoom(newRoom);
            this.ScheduleValidation(newRoom);

        }
        else if (nrooms.Length == 1)
        {
            var room = nrooms[0];
            room.AddPosition(global);
            this.ScheduleValidation(room);

        }
        else
        {
            var bySize = nrooms.OrderByDescending(r => r.Size);
            var largestRoom = bySize.First();

            largestRoom.AddPosition(global);

            foreach (var other in bySize.Skip(1))
            {
                largestRoom.Absorb(other);
                this.RemoveRoom(other);
            }

            this.ScheduleValidation(largestRoom);
        }
    }

    private Room? TryCreateRoom(IntVec3 origin)
    {
        var map = this.Map;

        //if (map.GetCell(origin) is not Cell cell)
        //    return null;
        if (!map.TryGetAllInt(origin, out var chunk, out var index))
            return null;

        var block = chunk.GetBlockDef(index);
        if (block.Block.IsRoomBorder || map.IsAboveHeightMap(origin))
            return null;

        var result = FloodFill.FloodFillRegion(
            map,
            origin,
            //(cell, pos) => !cell.IsRoomBorder);
            (chunk, index) => !chunk.GetBlockDef(index).Block.IsRoomBorder);

        if (!result.IsEnclosed || !result.Interior.Contains(origin))
            return null;

        return new Room(map, result.Interior)
        {
            Anchor = origin
        };
    }

    private bool TryRemovePosition(Room room, IntVec3 global, out List<Room> newRooms)
    {
        var map = this.Map;

        if (!room.Contains(global))
            throw new Exception();

        newRooms = [];
        map.TryGetAllInt(global, out var chunk, out var index);

        //if (!map.GetCell(global).IsRoomBorder)
        //    return false;

        if (chunk.GetBlockDef(index).Block.IsRoomBorder)
            return false;

        room.RemovePosition(global);

        //foreach (var n in global.GetAdjacentLazy())
        foreach(var offset in IntVec3.AdjacentIntVec3)
        {
            var n = global + offset;

            //if (!map.TryGetCell(n, out var cell))
            //    continue;
            if (!map.TryGetAllInt(n, out var nchunk, out var nindex))
                continue;

            //if (cell.IsRoomBorder)
            //    continue;
            if (nchunk.GetBlockDef(nindex).Block.IsRoomBorder)
                continue;

            // Check if the remaining interior is still connected.
            var area = FloodFill.BeginExclusiveAsList(map, n);

            if (area is not null)
            {
                if (room.Interior.Any(p => !area.Contains(p)))
                {
                    // Determine which region is the dominant room.
                    if (area.Count > (float)room.Interior.Count / 2)
                    {
                        var oldPositions = room.Interior;
                        room.Interior = area;

                        oldPositions.RemoveWhere(area.Contains);

                        newRooms.Add(new Room(map, oldPositions)
                        {
                            Anchor = oldPositions.First()
                        });
                    }
                    else
                    {
                        newRooms.Add(new Room(map, area)
                        {
                            Anchor = area.First()
                        });

                        room.RemovePositions(
                            [.. room.Interior.Where(area.Contains)]);
                    }
                }
            }
        }

        if (room.Interior.Count > 0 && !room.Interior.Contains(room.Anchor))
            room.Anchor = room.Interior.First();

        return newRooms.Count != 0;
    }

    void Validate()
    {
        while (this.ToValidate.Count > 0)
        {
            var room = this.ToValidate.Dequeue();

            if (!this.ScheduledForValidation.Remove(room))
                continue;

            // The room may have been removed while waiting in the queue.
            if (!this.Rooms.TryGetValue(room.ID, out var registered) ||
                registered != room)
                continue;

            room.RecalculateProperties();
            room.RefreshRendering();
        }
    }

    protected override void SaveExtra(SaveTag tag)
    {
        tag.Add(this.RoomIDSequence.Save("RoomIDSequence"));
    }

    internal void AddRoom(Room room)
    {
        room.ID = this.GetNextRoomID();
        this.Rooms.Add(room.ID, room);
    }

    internal Room FindRoom(int actorID)
    {
        return this.Rooms.Values.FirstOrDefault(r => r.OwnerRef == actorID);
    }

    internal Room GetRoom(int roomID)
    {
        return this.Rooms[roomID];
    }

    internal IEnumerable<Room> GetRoomsByOwner(Actor actor)
    {
        return this.GetRoomsByOwner(actor.RefId);
    }

    internal IEnumerable<Room> GetRoomsByOwner(int actorID)
    {
        return this.Rooms.Values.Where(r => r.OwnerRef == actorID);
    }
    
    internal override IEnumerable<Control> GetTooltipControls(InteractionTarget targetArgs)
    {
        if (targetArgs.Type != TargetType.Cell)
            yield break;
        var global = targetArgs.FaceGlobal;
        if (!this.TryGetRoomAt(global, out var room))
            yield break;
        var control = room.GetControl().ToPanelLabeled("Room");
        yield return control;
    }

    internal void Init()
    {
        return;
        var sw = Stopwatch.StartNew();
        foreach (var r in this.Rooms.Values)
            r.Validate();
        sw.Stop();
        $"rooms validated in {sw.ElapsedMilliseconds} ms".ToConsole();
        if (!this.Valid)
        {
            this.Valid = true;
            this.ScanMap();
        }
    }

    internal override void OnBlocksChanged(IEnumerable<IntVec3> positions)
    {
        foreach (var pos in positions)
            this.Handle(pos);
        this.Validate();
    }

    internal void RemoveRoom(Room room)
    {
        this.Rooms.Remove(room.ID);
        room.Remove();
    }

    internal override void ResolveReferences()
    {
        if (this.Rooms.Any())
        {
            this.ReconstructRooms();
        }
        else
        {
            this.ScanMapDense();
        }
        this.Validate();
    }
    // instead of selecting the room itself, add a tab when selecting a block that is contained in the room?

    public override void DrawBeforeWorld(MySpriteBatch sb, RenderContext ctx)
    {
        if (!Engine.DrawRooms)
            return;
        foreach (var room in this.Rooms.Values)
            room.Draw(ctx);
    }

    public Room GetRoomAt(IntVec3 global)
    {
        return this.Rooms.Values.FirstOrDefault(r => r.Contains(global));
    }

    public Room GetRoomBorderAt(IntVec3 global)
    {
        return this.Rooms.Values.FirstOrDefault(r => r.ContainsBorder(global));
    }

    public override void Load(SaveTag tag)
    {
        tag.TryGetTagValueOrDefault<int>("RoomIDSequence", out this.RoomIDSequence);
    }

    public override ISelectable QuerySelectable(CellSelection cell)
        => this.GetRoomAt(cell.Global + cell.Face) is Room r ? r : null;

    public override void Read(IDataReader r)
    {
        this.RoomIDSequence = r.ReadInt32();
        var count = r.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            var id = r.ReadInt32();
            var anchor = r.ReadIntVec3();
            this.AddRoomInt(new Room(this.Map, []) { ID = id, Anchor = anchor });
        }
    }

    public Room ReconstructRoom(int roomId, IntVec3 anchor)
    {
        var result = FloodFill.FloodFillRegion(
            this.Map,
            anchor,
            (cell, pos) => !cell.IsRoomBorder);

        if (!result.IsEnclosed)
        {
            throw new InvalidOperationException(
                $"Failed to reconstruct room {roomId} at {anchor}. " +
                $"Touched map edge: {result.TouchedMapEdge}, " +
                $"Touched above height: {result.TouchedAboveHeight}.");
        }

        var room = new Room(this.Map, result.Interior)
        {
            ID = roomId,
            Anchor = anchor
        };

        this.AddRoomInt(room);
        return room;
    }

    public bool TryGetRoom(int roomID, out Room room)
    {
        return this.Rooms.TryGetValue(roomID, out room);
    }

    public bool TryGetRoomAt(IntVec3 global, out Room room)
    {
        room = this.Rooms.Values.FirstOrDefault(r => r.Contains(global));
        return room != null;
    }

    public override void Write(IDataWriter w)
    {
        w.Write(this.RoomIDSequence);
        var rooms = this.Rooms.Values.Select(r => (id: r.ID, anchor: r.Anchor)).ToArray();
        w.Write(rooms.Length);
        foreach (var (id, anchor) in rooms)
        {
            w.Write(id);
            w.Write(anchor);
        }
    }

    public override string Name => "InsideManager";
}
