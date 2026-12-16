using Project1.Core.Blocks;
using Project1.Core.Entities.Actors;
using Project1.Core.Graphics;
using Project1.Core.Helpers;
using Project1.Core.Input;
using Project1.Core.Networking;
using Project1.Core.Rendering;
using Project1.Core.Screens;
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
using static Project1.Framework.TextInputHandler;

namespace Project1.Core.Rooms;

public sealed class RoomManager : TownComp
{
    int RoomIDSequence;
    int GetNextRoomID()
    {
        return this.RoomIDSequence++;
    }
    public override string Name => "InsideManager";
    readonly Dictionary<int, Room> Rooms = [];
    readonly Queue<Room> ToValidate = [];
    readonly HashSet<Room> ScheduledForValidation = [];
    private void ScheduleValidation(Room room)
    {
        if (this.ScheduledForValidation.Add(room))
            this.ToValidate.Enqueue(room);
    }
    public RoomManager(Town town)
    {
        this.Town = town;
        town.Map.Events.ListenTo<BlocksChangedEvent>(HandleBlocksChangedEvent);

    }
    private bool TryRemovePosition(Room room, IntVec3 global, out List<Room> newRooms)
    {
        var map = this.Map;

        if (!room.Contains(global))
            throw new Exception();

        newRooms = [];

        if (!map.GetCell(global).IsRoomBorder)
            return false;

        room.RemovePosition(global);

        foreach (var n in global.GetAdjacentLazy())
        {
            if (!map.TryGetCell(n, out var cell))
                continue;

            if (cell.IsRoomBorder)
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
    void HandleBlocksChangedEvent(BlocksChangedEvent e)
    {
        foreach (var cell in e.Changes.Select(c => c.Global))
            this.Handle(cell);
        this.Validate();
    }
    internal override void OnBlocksChanged(IEnumerable<IntVec3> positions)
    {
        foreach (var pos in positions)
            this.Handle(pos);
        this.Validate();
    }
    internal Room GetRoom(int roomID)
    {
        return this.Rooms[roomID];
    }
    public bool TryGetRoom(int roomID, out Room room)
    {
        return this.Rooms.TryGetValue(roomID, out room);
    }
    internal Room FindRoom(int actorID)
    {
        return this.Rooms.Values.FirstOrDefault(r => r.OwnerRef == actorID);
    }
    internal IEnumerable<Room> GetRoomsByOwner(Actor actor)
    {
        return this.GetRoomsByOwner(actor.RefId);
    }
    internal IEnumerable<Room> GetRoomsByOwner(int actorID)
    {
        return this.Rooms.Values.Where(r => r.OwnerRef == actorID);
    }
    bool Valid = true;
    internal void Init()
    {
        return;
        var sw = Stopwatch.StartNew();
        foreach(var r in this.Rooms.Values)
            r.Validate();
        sw.Stop();
        $"rooms validated in {sw.ElapsedMilliseconds} ms".ToConsole();
        if (!this.Valid)
        {
            this.Valid = true;
            this.ScanMap();
        }
    }
    //public override void Tick()
    //{
    //    this.Validate();  
    //}
    //void Validate()
    //{
    //    while (this.ToValidate.Count > 0)
    //    {
    //        var room = this.ToValidate.Dequeue();
    //        room.Validate();
    //    }
    //}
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
                //this.ToValidate.Enqueue(newRoom);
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

                if (cell.IsRoomBorder)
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
                        if (x == 12 && y == 16 && z == 60)
                        {
                            var n = new IntVec3(nx, ny, nz);

                            bool exists = map.TryGetCell(n, out var mapCell);
                            bool aboveHeight = exists && map.IsAboveHeightMap(n);
                            bool roomBorder = exists && mapCell.IsRoomBorder;

                            int keyy = MapBase.GetChunkKey(nx >> 4, ny >> 4);
                            bool chunkExists = chunkIndices.TryGetValue(keyy, out int neighborIndex);

                            bool wasVisited = false;

                            if (chunkExists && nz >= 0 && nz < maxHeight)
                            {
                                int index = (nz << 8) | ((ny & 15) << 4) | (nx & 15);
                                wasVisited = visited[neighborIndex][index] != 0;
                            }

                            ($"[RoomScanDense] Neighbor: {n}, Exists: {exists}, " +
                            $"Visited: {wasVisited}, AboveHeight: {aboveHeight}, " +
                            $"RoomBorder: {roomBorder}").ToConsole();
                        }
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

                        if (neighborCell.IsRoomBorder)
                            continue;

                        component.Add(
                            neighborChunkIndex * chunkVolume + neighborCellIndex);
                    }
                }
                totalComponents++;

                bool enclosed = !touchedMapEdge && !touchedAboveHeight;

                if (enclosed)
                    enclosedComponents++;

                if (enclosed && roomsCreated < 20)
                {
                    int currentChunkIndex = component[0] / chunkVolume;
                    int currentCellIndex = component[0] % chunkVolume;
                    var startChunk = chunks[currentChunkIndex].Value;

                    var start = new IntVec3(
                        startChunk.Start.X + (currentCellIndex & 15),
                        startChunk.Start.Y + ((currentCellIndex >> 4) & 15),
                        currentCellIndex >> 8);

                    $"[RoomScanDense] ENCLOSED Start: {start}, Interior: {component.Count}".ToConsole();
                }
                //if (diagnosticCount++ < 20)
                //{
                //    int currentChunkIndex = component[0] / chunkVolume;
                //    int currentCellIndex = component[0] % chunkVolume;
                //    var startChunk = chunks[currentChunkIndex].Value;

                //    var start = new IntVec3(
                //        startChunk.Start.X + (currentCellIndex & 15),
                //        startChunk.Start.Y + ((currentCellIndex >> 4) & 15),
                //        currentCellIndex >> 8);

                //    ($"[RoomScanDense] Start: {start}, Interior: {component.Count}, " +
                //    $"MapEdge: {touchedMapEdge}, AboveHeight: {touchedAboveHeight}, " +
                //    $"Enclosed: {!touchedMapEdge && !touchedAboveHeight}").ToConsole();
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
                //this.ToValidate.Enqueue(newRoom);
                this.ScheduleValidation(newRoom);

                roomsCreated++;
            }
        }

        sw.Stop();
        ($"[RoomScanDense] Components: {totalComponents}, " +
$"Enclosed: {enclosedComponents}, Rooms created: {roomsCreated}").ToConsole();
        $"[{this.Map.Net}] {this.Rooms.Count} rooms found in {sw.ElapsedMilliseconds} ms".ToConsole();
    }
    internal void AddRoom(Room room)
    {
        room.ID = this.GetNextRoomID();
        this.Rooms.Add(room.ID, room);
    }
    void AddRoomInt(Room room)
    {
        this.Rooms.Add(room.ID, room);
    }
    internal void RemoveRoom(Room room)
    {
        this.Rooms.Remove(room.ID);
        room.Remove();
    }

    void Handle(IntVec3 global)
    {
        var map = this.Map;
        var block = map.GetBlock(global);
        if (!block.IsRoomBorder)
        {
            if (this.TryGetRoomAt(global, out var existing))
            //{
                //existing.Invalidate();
                //this.ToValidate.Enqueue(existing);
            this.ScheduleValidation(existing);

            //}
            else
                this.TryConnectRoomsAtNew(global);
        }
        else
        {
            //if (this.TryGetRoomAt(global, out var existing))
            //{
            //    existing.Invalidate();
            //    if (existing.TryRemovePosition(global, out var newRooms)) // TODO this method is old and doesnt include edges
            //    {
            //        foreach (var newroom in newRooms)
            //            this.AddRoom(newroom);
            //    }
            //    else
            //    {
            //        if (existing.Interior.Count == 0)
            //            this.RemoveRoom(existing);
            //    }
            //    return; // temporary
            //}
            if (this.TryGetRoomAt(global, out var existing))
            {
                //existing.Invalidate();

                if (this.TryRemovePosition(existing, global, out var newRooms))
                {
                    //this.ToValidate.Enqueue(existing);
                    this.ScheduleValidation(existing);

                    foreach (var newRoom in newRooms)
                    {
                        this.AddRoom(newRoom);
                        //this.ToValidate.Enqueue(newRoom);
                        this.ScheduleValidation(newRoom);

                    }
                }
                else if (existing.Interior.Count == 0)
                {
                    this.RemoveRoom(existing);
                }
                else
                {
                    //this.ToValidate.Enqueue(existing);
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
                //foreach (var n in global.GetAdjacentLazy())
                //{
                //    // TODO check if a new indoors area has been created after placing this block
                //    if (Room.TryCreate(map, n) is Room newRoom)
                //        this.AddRoom(newRoom);
                //}
                for(int i = 0; i<IntVec3.AdjacentIntVec3.Length; i++)
                {
                    var n = global + IntVec3.AdjacentIntVec3[i];
                    if (this.TryCreateRoom(n) is Room newRoom)
                    {
                        this.AddRoom(newRoom);
                        //this.ToValidate.Enqueue(newRoom);
                        this.ScheduleValidation(newRoom);

                    }
                }
            }
        }
    }
    private Room TryCreateRoom(IntVec3 origin)
    {
        var map = this.Map;

        if (map.GetCell(origin) is not Cell cell)
            return null;

        if (cell.IsRoomBorder || map.IsAboveHeightMap(origin))
            return null;

        var result = FloodFill.FloodFillRegion(
            map,
            origin,
            (cell, pos) => !cell.IsRoomBorder);

        if (!result.IsEnclosed || !result.Interior.Contains(origin))
            return null;

        return new Room(map, result.Interior)
        {
            Anchor = origin
        };
    }
    //private void TryConnectRoomsAtNew(IntVec3 global)
    //{
    //    // TODO can optimize below
    //    var adjGlobals = global.GetAdjacentLazy();
    //    var adjRooms = adjGlobals.Select(this.GetRoomAt);
    //    var nrooms = adjRooms.OfType<Room>().Distinct().ToArray();

    //    if (adjGlobals.Any(g => this.Map.GetCell(g) is Cell cell && !cell.IsRoomBorder && this.GetRoomAt(g) is null))
    //    // if an adjacent cell is NOT a room boundary and it's not contained in an existing room
    //    // it means that it adjacent to an outdoors area. so delete all adjacent rooms
    //    {
    //        foreach (var r in nrooms)
    //            this.RemoveRoom(r);
    //        return;
    //    }

    //    if (nrooms.Length == 0) // if the position was surrounded by room borders, create a new room of size 1
    //    {
    //        var newroom = new Room(this, [global]) { Origin = global };
    //        this.AddRoom(newroom);
    //        return;
    //    }
    //    else if (nrooms.Length == 1)
    //    {
    //        var singleRoom = nrooms[0];
    //        singleRoom.AddPosition(global);
    //        singleRoom.Invalidate();
    //        return;
    //    }
    //    else
    //    {
    //        var bySize = nrooms.OrderByDescending(r => r.Size);
    //        var largestRoom = bySize.First();
    //        largestRoom.AddPosition(global);
    //        var otherRooms = bySize.Skip(1);
    //        foreach (var other in otherRooms)
    //        {
    //            largestRoom.Absorb(other);
    //            this.RemoveRoom(other);
    //        }
    //        largestRoom.Invalidate();
    //    }
    //}
    private void TryConnectRoomsAtNew(IntVec3 global)
    {
        var adjGlobals = global.GetAdjacentLazy();
        var adjRooms = adjGlobals.Select(this.GetRoomAt);
        var nrooms = adjRooms.OfType<Room>().Distinct().ToArray();

        if (adjGlobals.Any(g =>
            this.Map.GetCell(g) is Cell cell &&
            !cell.IsRoomBorder &&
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
            //this.ToValidate.Enqueue(newRoom);
            this.ScheduleValidation(newRoom);

        }
        else if (nrooms.Length == 1)
        {
            var room = nrooms[0];
            room.AddPosition(global);
            //room.Invalidate();
            //this.ToValidate.Enqueue(room);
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

            //largestRoom.Invalidate();
            //this.ToValidate.Enqueue(largestRoom);
            this.ScheduleValidation(largestRoom);

        }
    }
    public override ISelectable QuerySelectable(CellSelection cell)
        => this.GetRoomAt(cell.Global + cell.Face) is Room r ? r : null;
        // instead of selecting the room itself, add a tab when selecting a block that is contained in the room?
    
    public override void DrawBeforeWorld(MySpriteBatch sb, RenderContext ctx)
    {
        if (!Engine.DrawRooms)
            return;
        foreach (var room in this.Rooms.Values)
            room.Draw(ctx);
    }

    public bool TryGetRoomAt(IntVec3 global, out Room room)
    {
        room = this.Rooms.Values.FirstOrDefault(r => r.Contains(global));
        return room != null;
    }
    public Room GetRoomAt(IntVec3 global)
    {
        return this.Rooms.Values.FirstOrDefault(r => r.Contains(global));
    }
    public Room GetRoomBorderAt(IntVec3 global)
    {
        return this.Rooms.Values.FirstOrDefault(r => r.ContainsBorder(global));
    }
    //internal override void OnTooltipCreated(Control tooltip, InteractionTarget targetArgs)
    //{
    //    if (targetArgs.Type != TargetType.Cell)
    //        return;
    //    var global = targetArgs.FaceGlobal;
    //    if (!this.TryGetRoomAt(global, out var room))
    //        return;
    //    var control = room.GetControl().ToPanelLabeled("Room");
    //    tooltip.AddControlsBottomLeft(control);
    //}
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
    internal override void ResolveReferences()
    {
        if (this.Rooms.Any())
        {
            this.ReconstructRooms();
        }
        else
        {
            //this.ScanMap();
            this.ScanMapDense();
        }
        this.Validate();
    }
    protected override void SaveExtra(SaveTag tag)
    {
        //this.Rooms.Values.TrySaveNewBEST(tag, "Rooms");
        tag.Add(this.RoomIDSequence.Save("RoomIDSequence"));
        //this.Valid.Save(tag, "Valid");
    }
    public override void Load(SaveTag tag)
    {
        //this.Rooms.Load(tag, "Rooms", r => { r.Map = this.Map; return r.ID; });
        tag.TryGetTagValueOrDefault<int>("RoomIDSequence", out this.RoomIDSequence);
        //tag.TryGetTagValue("Valid", ref this.Valid);
    }
    public override void Write(IDataWriter w)
    {
        w.Write(this.RoomIDSequence);
        //w.Write(this.Rooms.Values.ToList());
        //w.Write(this.Valid);

        var rooms = this.Rooms.Values.Select(r => (id: r.ID, anchor: r.Anchor)).ToArray();
        w.Write(rooms.Length);
        foreach(var (id, anchor) in rooms)
        {
            w.Write(id);
            w.Write(anchor);
        }
    }
    public override void Read(IDataReader r)
    {
        this.RoomIDSequence = r.ReadInt32();
        //this.Rooms.Read(r, room => room.ID, this.Map);
        //foreach (var room in this.Rooms.Values)
        //{
        //    room.Map = this.Map;
        //    this.ToValidate.Enqueue(room);
        //}
        ////this.Validate();
        //this.Valid = r.ReadBoolean();
        var count = r.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            var id = r.ReadInt32();
            var anchor = r.ReadIntVec3();
            this.AddRoomInt(new Room(this.Map, []) { ID = id, Anchor = anchor });
            //var room = ReconstructRoom(id, start);
            //$"[CLIENT] {room} reconstructed".ToConsole();
        }
    }
    void ReconstructRooms()
    {
        foreach(var r in this.Rooms.Values)
        {
            var start = r.Anchor;
            var result = FloodFill.FloodFillRegion(
            this.Map,
            start,
            (cell, pos) => !cell.IsRoomBorder);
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
            $"[CLIENT] {r} reconstructed".ToConsole();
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
}
