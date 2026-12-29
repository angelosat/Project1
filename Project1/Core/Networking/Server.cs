using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Loot;
using Project1.Core.Networking.Packets;
using Project1.Core.Networking.Simulation;
using Project1.Core.Screens;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Inventory;
using Project1.Core.UI;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace Project1.Core.Networking;

public class Server : NetEndpoint
{
    public override bool IsServer => true;
    public override bool IsClient => false;
    ulong _tick;
    public override ulong CurrentTick => this._tick;// ServerClock.TotalMilliseconds;

    readonly string _name = "Server";
    public override string ToString()
    {
        return this._name;
    }
    // TODO: figure out why it's glitching out if I set it lower than 10
    public const int ClockIntervalMS = 10;// 10 is working

    static bool IsRunning;

    public bool IsSaving;

    //ConsoleBoxAsync _Console;
    public override ConsoleBoxAsync ConsoleBox => field ??= new ConsoleBoxAsync(new(800, 500)) { FadeText = false, Autoscroll = true };
    //{
    //    get
    //    {
    //        this._Console ??= new ConsoleBoxAsync(new(800, 500)) { FadeText = false };
    //        return this._Console;
    //    }
    //}
    public const int SnapshotIntervalMS = 10;// send 60 snapshots per second to clients
    public const int LightIntervalMS = 10;// send 60 light updates per second to clients
    readonly NetworkStream PlayerCommandsStream = new(ReliabilityType.OrderedReliable, false);
    /// <summary>
    /// Contains objects that have changed since the last world delta state update
    /// </summary>
    public HashSet<Entity> EntitiesChangedSinceLastSnapshot = [];
    [Obsolete]
    protected override void Post(GameEvent e)
    {
        this.Events.Post(e.Payload);
        this.World.Events.Post(e.Payload);

        GameMode.Current.HandleEvent(this, e);
        foreach (var item in Game1.Instance.GameComponents)
            item.OnGameEvent(e);
    }

    static Server _Instance;
    public static Server Instance => _Instance ??= new Server();
    public Server()
    {
        this.Players = new PlayerList(this);
        //Registry.EndpointHooks.HookTo(this.Events);
        this.ChatService = new(this);
    }

    static int _playerID = 1;
    public static int PlayerID => _playerID++;
    private void AdvanceClock()
    {
        this._tick++;
    }

    public override WorldBase World { get; set; }
    public static int Port = 5541;
    static Socket Listener;
    public PlayerList Players;

    public override IEnumerable<PlayerData> GetPlayers()
    {
        return this.Players.GetList();
    }

    public static RandomThreaded Random;

    public static void Stop()
    {
        IsRunning = false;
        Listener?.Close();

        Instance.ConsoleBox.Write("SERVER", "Stopped");
        Instance.ResetOutgoingStreams();

        Instance.Players = new PlayerList(Instance);
        Instance.World = null;
        Connections = new ConcurrentDictionary<EndPoint, UdpConnection>();
        Instance.Speed = 0;
    }
    public static void Start()
    {
        IsRunning = false;

        Instance.Speed = 0;
        Instance.ResetOutgoingStreams();

        Connections = new ConcurrentDictionary<EndPoint, UdpConnection>();
        Instance.ConsoleBox.Write("SERVER", "Started");
        Listener?.Close();
        Listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        Listener.ReceiveBufferSize = Listener.SendBufferSize = Packet.Size;
        var anyIP = new IPEndPoint(IPAddress.Any, Port);
        Listener.Bind(anyIP);


        //// IGNORE CONNECTIONRESET EXCEPTIONS
        ////int SIO_UDP_CONNRESET = -1744830452;
        ////Listener.IOControl(
        ////    (IOControlCode)SIO_UDP_CONNRESET,
        ////    new byte[] { 0, 0, 0, 0 },
        ////    null
        ////);

        uint IOC_IN = 0x80000000;
        uint IOC_VENDOR = 0x18000000;
        uint SIO_UDP_CONNRESET = IOC_IN | IOC_VENDOR | 12;
        Listener.IOControl((int)SIO_UDP_CONNRESET, new byte[] { Convert.ToByte(false) }, null);

        IsRunning = true;
        var state = new UdpConnection("server listener", Listener)
        {
            Buffer = new byte[Packet.Size],
            IP = new IPEndPoint(IPAddress.Any, Port)
        };
       
        Listener.BeginReceiveFrom(
            state.Buffer, 0, state.Buffer.Length,
            SocketFlags.None, ref state.IP, ReceiveMessage, state);
        Instance.ConsoleBox.Write(Color.Yellow, "SERVER", $"Listening to port {Port} ...");
    }
    int _Speed = 0;// 1;
    public override int Speed { get => this._Speed; protected set => this._Speed = value; }
    readonly float BlockUpdateTimerMax = 1;
    float BlockUpdateTimer = 0;
    public void Tick(GameTime gt)
    {
        if (!IsRunning)
            return;
        HandleIncoming();
        HandleIncomingOrdered();
        GameMode.Current?.Update(Instance);
        if (Instance.IsSaving)
            return;
        var lastTick = this.CurrentTick;
        this.TickMaps();
        this.FlushSnapshots(lastTick);
        this.WritePlayerSpecificNew();
        this.FlushStreams(false);
        this.SendPackets();
    }
    private void WritePlayerSpecificNew()
    {
        // SEND PLAYER SPECIFIC ACKS
        foreach (var player in this.Players.GetList())
        {
            PacketAcks.Send(player);
        }
    }
    private void FlushStreams(bool isSimulation)
    {
        foreach (var stream in this.StreamsArray.Append(this.PlayerCommandsStream).Where(s => s.IsSimulation == isSimulation))
            {
            // append per-player specific data
            foreach (var player in this.GetPlayers())
            {
                MemoryStream mem = stream.Reliability switch
                {
                    ReliabilityType.Unreliable => (MemoryStream)player.StreamUnreliable.BaseStream,
                    ReliabilityType.OrderedReliable => (MemoryStream)player.StreamReliable.BaseStream,
                    _ => null
                };
                if (mem is null)
                    break;
                var data = stream.GetBytes(mem);
                var p = Packet.Create(player, PacketType.MergedPackets, data, stream.Reliability);
                p.Synced = true;
                //p.Tick = stream.IsSimulation ? this.CurrentTick : SimulationTick.Immediate;
                if (stream.IsSimulation)
                    p.Tick = this.CurrentTick;
                this.Enqueue(player, p);
            }
            stream.Reset();
        }
    }
    private void SendPackets()
    {
        this.SendUnreliable();
        this.TryResendPacketsFirst(); //try resend first or all?
        this.SendOrderedReliable();
    }
    protected void ResetOutgoingStreams()
    {
        foreach (var s in this.StreamsArray.Append(this.PlayerCommandsStream))
            s.Reset();
    }
    private void TickMaps()
    {
        this.MainView?.Update();
        for (int i = 0; i < this.Speed; i++)
        {
            this.MainView.Tick(1);
            this.World.Tick();
            foreach (var map in this.World.Maps)
            {
                map.Tick();
                map.Validate();
            }
            this.BlockUpdateTimer--;
            if (this.BlockUpdateTimer <= 0)
            {
                this.BlockUpdateTimer = Instance.BlockUpdateTimerMax;
                this.SendRandomBlockUpdates();
            }
            this.FlushStreams(true);
            //this.FlushSnapshots();
            this.AdvanceClock();
        }
    }

    
    public override IDataWriter BeginPacketImmediate(PacketId pType)
    {
        return PacketBuilder.Create(this.PlayerCommandsStream.Writer, pType);
    }
    public IDataWriter BeginTimestamped(int pType)
    {
        return PacketBuilder.Create(this.OutgoingStreamTimestamped, pType);
    }


    public static int RandomBlockUpdatesCount = 1;
    static int RandomBlockUpdateIndex = 0;
    void SendRandomBlockUpdates() // TODO: move this to map class. server object shouldn't contain map logic
    {
        //return;
        //var tosend = new IntVec3[Instance.Map.ActiveChunks.Count];
        //var k = 0;
        //foreach (var chunk in Instance.Map.ActiveChunks.Values)
        //{
        //    var randcell = chunk.GetRandomCellInOrder(RandomBlockUpdateIndex);
        //    var global = randcell.ToGlobal(chunk);
        //    Instance.Map.RandomBlockUpdate(global);
        //    tosend[k++] = global;
        //}
        //RandomBlockUpdateIndex++;
        //if (RandomBlockUpdateIndex == Chunk.Volume)
        //    RandomBlockUpdateIndex = 0;
        //PacketRandomBlockUpdates.Send(this, tosend);
    }

    private static void HandleIncoming()
    {
        foreach (var player in from conn in Connections select conn.Value.Player)
            while (player.IncomingAll.TryDequeue(out Packet msg))
            {
                if ((msg.Reliability & ReliabilityType.Reliable) == ReliabilityType.Reliable)
                    player.IncomingOrderedReliable.Enqueue(msg.OrderedReliableID, msg);
                else
                    HandleMessage(msg);
            }
    }
    private static void HandleIncomingOrdered()
    {
        foreach (var player in from conn in Connections select conn.Value.Player)
            while (player.IncomingOrderedReliable.Count > 0)
            {
                var packet = player.IncomingOrderedReliable.Peek();
                long nextid = packet.OrderedReliableID;
                if (nextid == player.RemoteOrderedReliableSequence + 1)
                {
                    player.RemoteOrderedReliableSequence = nextid;
                    player.IncomingOrderedReliable.Dequeue();
                    HandleMessage(packet);
                }
                else
                    return;
            }
    }

    void SendUnreliable()
    {
        foreach (var player in this.Players.GetList())
            while (player.OutUnreliable.Any())
            {
                if (!player.OutUnreliable.TryDequeue(out Packet p))
                    return;
                p.BeginSendTo(Listener, player.IP);
            }
    }

    void SendOrderedReliable()
    {
        foreach (var player in this.Players.GetList())
            while (!player.OutReliable.IsEmpty)
            {
                if (!player.OutReliable.TryDequeue(out Packet packet))
                    return;
                packet.Player.WaitingForAck[packet.ID] = packet;
                
                packet.BeginSendTo(Listener, player.IP);
            }
    }

    void TryResendPacketsFirst()
    {
        foreach (var player in this.Players.GetList())
        {
            if(NetworkHelper.TryResend(Listener, player.IP, player) is { } timedout)
            {
                this.ConsoleBox.Write(ConsoleMessageTypes.Acks, Color.Orange, "SERVER", "Send retries exceeded maximum for packet " + timedout);
                this.ConsoleBox.Write(Color.Red, "SERVER", player.Name + " timed out");
                CloseConnection(player.Connection);
            }
        }
    }

   
    internal void Enqueue(PacketType type, ReliabilityType reliability, byte[] data, bool sync = true)
    {
        if (!sync)
            throw new NotImplementedException(); // TODO NET: I NEVER PASS SYNC AS FALSE SO REMOVE IT AND ALL LOGIC SURROUNDING IT
        foreach (var player in this.Players.GetList())
        {
            var p = Packet.Create(player, type, data, reliability);
            p.Synced = sync;
            //p.Tick = this.CurrentTick;
            this.Enqueue(player, p);
        }
    }
    internal void Enqueue(PlayerData player, Packet packet)
    {
        if ((packet.Reliability & ReliabilityType.Reliable) == ReliabilityType.Reliable)
        {
            //if (packet.Reliability == ReliabilityType.OrderedReliable)
            //    packet.Tick = this.CurrentTick;
            player.OutReliable.Enqueue(packet);
        }
        else
            player.OutUnreliable.Enqueue(packet);
    }
    public override void Enqueue(PacketType type, byte[] data, ReliabilityType send)
    {
        if (data.Length > 60000)
        {
            foreach (var player in this.Players.GetList())
            {
                throw new NotImplementedException();
            }
            return;
        }
        foreach (var player in this.Players.GetList())
            this.Enqueue(player, Packet.Create(player, type, data, send));
    }
    internal void Enqueue(PacketType type, byte[] data, ReliabilityType send, Vector3 global)
    {
        this.Enqueue(type, data, send, player => player.IsWithin(global));
    }
    internal void Enqueue(PacketType type, byte[] data, ReliabilityType send, Vector3 global, bool sync)
    {
        foreach (var player in this.Players.GetList().Where(player => player.IsWithin(global)))
        {
            var p = Packet.Create(player, type, data, send);
            p.Synced = sync;
            //p.Tick = this.CurrentTick;
            this.Enqueue(player, p);
        }
    }
    internal void Enqueue(PacketType type, byte[] data, ReliabilityType send, Func<PlayerData, bool> filter)
    {
        if (data.Length > 60000)
        {
            foreach (var player in this.Players.GetList().Where(filter))
            {
                throw new NotImplementedException();
            }
            return;
        }
        foreach (var player in this.Players.GetList().Where(filter))
            this.Enqueue(player, Packet.Create(player, type, data, send));
    }

    public BinaryWriter OutgoingStreamUnreliable => this.GetStream(ReliabilityType.Unreliable).Writer;// this[ReliabilityType.Unreliable];
    public BinaryWriter OutgoingStreamOrderedReliable => this.GetStream(ReliabilityType.OrderedReliable).Writer;// this[ReliabilityType.OrderedReliable];
    public BinaryWriter OutgoingStreamReliable => this.GetStream(ReliabilityType.Reliable).Writer;// this[ReliabilityType.Reliable];


    public BinaryWriter OutgoingStreamTimestamped = new(new MemoryStream());

    public override BinaryWriter GetOutgoingStreamOrderedReliable()
    {
        return this.OutgoingStreamOrderedReliable;
    }
    
    static ConcurrentDictionary<EndPoint, UdpConnection> Connections = new();

    //static void ReceiveMessage(IAsyncResult ar)
    //{
    //    UdpConnection receiveState = (UdpConnection)ar.AsyncState;
    //    Socket socket = receiveState.Socket;

    //    if (!IsRunning || !ReferenceEquals(socket, Listener))
    //        return;

    //    EndPoint remoteIP = new IPEndPoint(IPAddress.Any, Port);
    //    UdpConnection connection = null;
    //    try
    //    {
    //        int bytesRead = socket.EndReceiveFrom(ar, ref remoteIP);
    //        if (bytesRead <= 0)
    //            return;

    //        byte[] bytesReceived = receiveState.Buffer.Take(bytesRead).ToArray();

    //        receiveState.Buffer = new byte[Packet.Size];

    //        EndPoint anyIP = new IPEndPoint(IPAddress.Any, Port);

    //        socket.BeginReceiveFrom(
    //            receiveState.Buffer, 0, receiveState.Buffer.Length,
    //            SocketFlags.None, ref anyIP, ReceiveMessage, receiveState);

    //        Packet packet = Packet.Read(bytesReceived);

    //        if (!Connections.TryGetValue(remoteIP, out connection))
    //        {
    //            if (packet.PacketType != PacketType.RequestConnection)
    //                return;

    //            connection = Connections.GetOrAdd(remoteIP, CreateConnection);

    //            Server.Instance.ConsoleBox.Write(Color.Yellow, "SERVER", remoteIP + " connecting...");
    //        }
    //        packet.Connection = connection;
    //        var player = connection.Player;
    //        packet.Player = player;

    //        player.IncomingAll.Enqueue(packet);

    //        if ((packet.Reliability & ReliabilityType.Reliable) == ReliabilityType.Reliable)
    //            player.AckQueue.Enqueue(packet.ID);
    //    }
    //    catch (InvalidDataException e)
    //    {
    //        // Discard malformed packet.
    //    }
    //    catch (SocketException e)
    //    {
    //        if (!IsRunning || !ReferenceEquals(socket, Listener))
    //            return;

    //        Server.Instance.ConsoleBox.Write(
    //            Color.Red, "SERVER", $"Socket error: {e.SocketErrorCode}");
    //    }
    //    catch (ObjectDisposedException) { }
    //}
    private static void BeginReceive(Socket socket, UdpConnection receiveState)
    {
        receiveState.Buffer = new byte[Packet.Size];

        EndPoint anyIP = new IPEndPoint(IPAddress.Any, Port);

        socket.BeginReceiveFrom(
            receiveState.Buffer, 0, receiveState.Buffer.Length,
            SocketFlags.None, ref anyIP, ReceiveMessage, receiveState);
    }

    static void ReceiveMessage(IAsyncResult ar)
    {
        UdpConnection receiveState = (UdpConnection)ar.AsyncState;
        Socket socket = receiveState.Socket;
        var connections = Connections;

        if (!IsRunning || !ReferenceEquals(socket, Listener))
            return;

        EndPoint remoteIP = new IPEndPoint(IPAddress.Any, Port);

        try
        {
            int bytesRead = socket.EndReceiveFrom(ar, ref remoteIP);
            if (bytesRead <= 0)
                return;

            byte[] bytesReceived = receiveState.Buffer.Take(bytesRead).ToArray();

            BeginReceive(socket, receiveState);

            Packet packet = Packet.Read(bytesReceived);

            if (!IsRunning ||
                !ReferenceEquals(socket, Listener) ||
                !ReferenceEquals(connections, Connections))
                return;

            if (!connections.TryGetValue(remoteIP, out UdpConnection connection))
            {
                if (packet.PacketType != PacketType.RequestConnection)
                    return;

                connection = connections.GetOrAdd(remoteIP, CreateConnection);

                Server.Instance.ConsoleBox.Write(
                    Color.Yellow, "SERVER", remoteIP + " connecting...");
            }

            if (!IsRunning ||
                !ReferenceEquals(socket, Listener) ||
                !ReferenceEquals(connections, Connections))
                return;

            packet.Connection = connection;
            var player = connection.Player;
            packet.Player = player;

            player.IncomingAll.Enqueue(packet);

            if ((packet.Reliability & ReliabilityType.Reliable) == ReliabilityType.Reliable)
                player.AckQueue.Enqueue(packet.ID);
        }
        catch (InvalidDataException)
        {
            // Discard malformed packet.
        }
        catch (SocketException e)
        {
            if (!IsRunning || !ReferenceEquals(socket, Listener))
                return;

            Server.Instance.ConsoleBox.Write(
                Color.Red, "SERVER", $"Socket error: {e.SocketErrorCode}");

            try
            {
                BeginReceive(socket, receiveState);
            }
            catch (SocketException recoveryError)
            {
                Server.Instance.ConsoleBox.Write(
                    Color.Red, "SERVER",
                    $"Failed to restart receive loop: {recoveryError.SocketErrorCode}");
            }
            catch (ObjectDisposedException) { }
        }
        catch (ObjectDisposedException) { }
    }
    private static UdpConnection CreateConnection(EndPoint remoteIP)
    {
        var newPlayer = new PlayerData(remoteIP);
        var newConnection = new UdpConnection(newPlayer.IP.ToString(), remoteIP)
        {
            Player = newPlayer
        };
        newPlayer.Connection = newConnection;

        newConnection.Ping = new System.Diagnostics.Stopwatch();

        return newConnection;
    }

    private static void HandleMessage(Packet msg)
    {
        var r = msg.Reader;
        switch (msg.PacketType)
        {
            case PacketType.RequestConnection:

                string name = msg.Reader.ReadString();

                Instance.ConsoleBox.Write(Color.Lime, "SERVER", name + " connected from " + msg.Connection.IP);

                PlayerData pl = msg.Connection.Player;
                pl.Name = name;
                pl.ID = PlayerID;
                pl.SuggestedSpeed = Instance.Speed;
                msg.Player = pl;

                // send packet back to the player
                Instance.Enqueue(pl, Packet.Create(msg.Player, msg.PacketType, Network.Serialize(w =>
                {
                    w.Write(msg.Player.ID);
                    Instance.Players.Write(w);
                    w.Write(Instance.Speed);
                }), ReliabilityType.Reliable | ReliabilityType.Ordered));

                PacketPlayerConnecting.Send(Instance, msg.Player);

                // add to players when entering world instead?
                Instance.Players.Add(pl);
                GameMode.Current.PlayerConnected(Instance, msg.Player);
                Instance.Events.Post(new PlayerConnectedEvent(pl, true));

                return;

            case PacketType.PlayerDisconnected:
                CloseConnection(msg.Connection);
                break;

            case PacketType.PlayerServerCommand:
                CommandParser.Execute(Instance, msg.Player, r.ReadASCII());
                break;

            case PacketType.MergedPackets:
                UnmergePackets(msg);
                break;

            default:
                break;
        }
    }

    public void SpawnRequestFromTemplate(int templateID, InteractionTarget target)
    {
        var template = GameObject.Templates[templateID] as Entity;
        var entity = template.Clone(1) as Entity;
        entity.SetStackSize(entity.StackMax);
        entity.Randomize(Random);
        entity.Validate();
        //target.Map = Instance.Map;
        //this.Map.World.Register(entity, immediate: true);
        var map = target.Map;
        //map.World.Register(entity, immediate: true);
        EntitySystem.RegisterDebug(entity, map.World);
        switch (target.Type)
        {
            case TargetType.Slot:
                //target.Slot.Assign(entity);
                InventorySystem.SlotAssign(target.Slot, entity);
                break;

            case TargetType.Cell:
                //this.Map.Spawn(entity, target.Global, Vector3.Zero, immediate: true);
                EntitySystem.SpawnDebug(entity, map, target.Global, Vector3.Zero);
                break;

            default:
                break;
        }
    }

    internal void KickPlayer(int plid)
    {
        CloseConnection(Instance.Players.GetList().First(p => p.ID == plid).Connection);
    }

    static void CloseConnection(UdpConnection connection)
    {
        if (!Connections.TryRemove(connection.IP, out UdpConnection existing))
        {
            ("Tried to close nonexistent connection").ToConsole();
            return;
        }
        existing.Ping.Stop();
        "connection closed".ToConsole();
        Instance.Players.Remove(existing.Player);
        PacketPlayerDisconnected.Send(Instance, existing.Player.ID);
    }

    /// <summary>
    /// Releases the object's networkID.
    /// </summary>
    /// <param name="objNetID"></param>
    public override bool DisposeObject(Entity obj)
    {
        return this.DisposeObject(obj.RefId);
    }
    /// <summary>
    /// Releases the object's networkID.
    /// </summary>
    /// <param name="objNetID"></param>
    public override bool DisposeObject(int netID)
    {
        return this.World.DisposeEntity(netID);
    }
   
    public void AddMap(MapBase map)
    {
        Registry.MapEventHooksServer.HookTo(map.Events);
        foreach (var obj in map.World.Entities)
            obj.OnMapLoaded(map);
        map.ResolveReferences();
        Random = new RandomThreaded(map.Random);
        map.Validate();
        map.World.Events.Post(new MapAttachedToWorldEvent(map));

    }
    internal void UnloadMap(MapId mapid)
    {
        var map = this.World.Get(mapid);
        Registry.MapEventHooksServer.UnHook(map.Events);
    }
    internal void SetWorld(WorldBase world)
    {
        world.Events.IsAuthoritative = true;
        this.World = world;
        this.World.Net = this;
      
        Registry.WorldEventHooksServer.HookTo(world.Events);
        world.Events.Post(new WorldInitializingEvent((StaticWorld)world));
    }
    public override MapView ViewMap(MapId mapid)
    {
        var map = this.World.Get(mapid);
        var camera = new Camera();
        var bounds = Game1.Bounds;
        this.MainView = new(bounds.Width, bounds.Height, map, camera);//, renderer);
        return this.MainView;
    }
    public override bool TryGetNetworkObject(int netID, out Entity obj)
    {
        return this.World.TryGetEntity(netID, out obj);
    }
    private void FlushSnapshots(double tick)
    {
        /// always send snapshots every frame, even empty ones. so that the client can interpolate correctly
        // i had to stop sending empty snapshots because after resuming from pause, entities "jumped" to their real position in the clients
        //if (this.EntitiesChangedSinceLastSnapshot.Count == 0)
        //    return;
        if (this.Speed == 0) // this seems to fix both entities glitching after resuming from pause and entities micro-snapping before moving in fast speeds
            return;
        PacketSnapshots.Send(this, this.EntitiesChangedSinceLastSnapshot, tick);
        this.EntitiesChangedSinceLastSnapshot.Clear();
    }
    public override bool LogStateChange(Entity entity)
    {
        return this.EntitiesChangedSinceLastSnapshot.Add(entity);// this.World.Entities[netID]);
    }
    public RandomThreaded GetRandom() => Random;

    //public override void PopLoot(LootTable table, Vector3 startPosition, Vector3 startVelocity)
    //{
    //    foreach (var obj in table.GenerateLoot(Random))
    //        this.PopLoot(obj, startPosition, startVelocity);
    //}
    //public override void PopLoot(GameObject obj, Vector3 startPosition, Vector3 startVelocity)
    //{
    //    obj.Global = startPosition;
    //    obj.Velocity = LootSystem.RandomPopVelocity(Random);
    //}

    internal bool UnloadWorld()
    {
        if (!Connections.IsEmpty)
        {
            this.ConsoleBox.Write(Color.Red, "SERVER", "Can't unload world while active connections exist");
            return false;
        }
        if (this.World is not null)
            this.ConsoleBox.Write(Color.Lime, "SERVER", "World " + this.World.Name + " unloaded");
        this.World = null;
        return true;
    }

    ServerCommandParser Parser;
    public static void Command(string command)
    {
        if (Instance.Parser == null)
            Instance.Parser = new ServerCommandParser(Instance);
        Instance.Parser.Command(command);
    }

    private static void UnmergePackets(Packet packet)
    {
        var player = packet.Player;
        var r = packet.PacketReader as DataReader;
        var lastHandled = -1;

        while (r.Position < r.Length)
        {
            var typeID = r.ReadInt32();
            //var typed = (PacketId)typeID;
            var lastPos = r.Position;

            Instance.HandlePacket(typeID, packet);
            if (r.Position == lastPos)
                // if the stream position hasn't changed, and we're still not at the end, it means that there are no packet handlers registered to read the next set of data. break or throw?
                //throw new Exception();
                break; // i think that's the price of not sending the length as the header and just continuing to read until the packethandler is invalid, which implies we reached the end. but that doesnt sound very clean
            lastHandled = typeID;
        }
    }

    public static void StartSaving()
    {
        Instance.IsSaving = true;
        PacketSaving.Send(Instance);
    }
    public static void FinishSaving()
    {
        Instance.IsSaving = false;
        PacketSaving.Send(Instance);
    }
    public override PlayerData CurrentPlayer => null; //placeholder until a server session supports a player and not just be dedicated
    public override PlayerData GetPlayer()
    {
        return this.CurrentPlayer;
    }
    public override PlayerData GetPlayer(int id)
    {
        return this.Players.GetPlayer(id);
    }
    public override void SetSpeed(int playerID, int speed)
    {
        this.GetPlayer(playerID).SuggestedSpeed = speed;
        var newspeed = this.Players.GetLowestSpeed();
        this.Speed = newspeed;
    }
    public override void Report(string text)
    {
        $"{this}: {text}".ToConsole();
    }

    public void SyncReport(string text)
    {
        this.Report(text);
        Network.SyncReport(this, text);
    }
}