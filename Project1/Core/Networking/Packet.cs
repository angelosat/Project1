using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Serialization;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace Project1.Core.Networking
{
    public enum PacketType
    {
        PlayerDisconnected = 1, 
        PlayerEnterWorld, 
        AssignCharacter, 
        RequestConnection,
        ServerBroadcast,
        SpawnChildObject,
        PlayerServerCommand,
        MergedPackets,
    }

    [Flags]
    public enum ReliabilityType { Unreliable = 0, Ordered = 0x1, Reliable = 0x2, OrderedReliable = 0x3 }

    public class Packet
    {
        public const int MaxAttempts = 5;
        public const int Size = 65535 * 2;
        public long ID;
        public long OrderedReliableID;
        public EndPoint Sender;
        public EndPoint Recipient;
        public ReliabilityType Reliability;
        public SimulationTick? Tick;
        public bool IsCompressed = true; //until i remove the code that blindly compressed everything
        public bool Synced;
        /// <summary>
        /// The connection from which the packet has been received, is null if the packet has just been created
        /// </summary>
        public UdpConnection Connection;
        public Stopwatch RTT;
        public PacketType PacketType;
        public int Length;
        public byte[] Payload;
        public byte[] Decompressed;
        public Socket Socket;
        public int Retries;
        public PlayerData Player;
        public System.Threading.Timer ResendTimer;
        public BinaryReader Reader; //create a reader the moment the packet is received. instead of creating reader in the client and server instances
        public IDataReader PacketReader;
        protected Packet() { }
        public Packet(long id, PacketType type, int length, byte[] payload)
        {
            this.RTT = new Stopwatch();
            this.ID = id;
            this.PacketType = type;
            this.Length = length;
            this.Payload = payload;
            this.Retries = MaxAttempts;
            this.IsCompressed = payload.Length >= Network.CompressionThreshold; // do i need to set this here or when a packet is received?
        }
        private static void RequireRemaining(BinaryReader reader, int count)
        {
            if (reader.BaseStream.Length - reader.BaseStream.Position < count)
                throw new InvalidDataException("Incomplete packet.");
        }

        static public Packet Read(byte[] data)
        {
            using BinaryReader reader = new(new MemoryStream(data));

            // Minimum header:
            // ID (8) + Reliability (4) + Type (1) + Compressed (1)
            // + Payload length (4) + Synced (1) + HasTick (1)
            if (data.Length < 20)
                throw new InvalidDataException("Packet is too small.");

            long id = reader.ReadInt64();

            ReliabilityType sendType = (ReliabilityType)reader.ReadInt32();

            if (sendType != ReliabilityType.Unreliable &&
                sendType != ReliabilityType.Ordered &&
                sendType != ReliabilityType.Reliable &&
                sendType != ReliabilityType.OrderedReliable)
                throw new InvalidDataException("Invalid reliability type.");

            long orderReliableseq = 0;

            if (sendType == ReliabilityType.OrderedReliable)
            {
                RequireRemaining(reader, 16);
                orderReliableseq = reader.ReadInt64();
            }

            PacketType type = (PacketType)reader.ReadByte();

            if (!Enum.IsDefined(typeof(PacketType), type))
                throw new InvalidDataException("Invalid packet type.");

            bool isCompressed = reader.ReadBoolean();
            int length = reader.ReadInt32();
            if (length > Network.MaxDecompressedPacketSize)
                throw new InvalidDataException("Packet payload exceeds the maximum allowed size.");
            // Payload must fit, leaving at least Synced and HasTick.
            if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position - 2)
                throw new InvalidDataException("Invalid packet payload length.");
   
            byte[] payload = reader.ReadBytes(length);

            if (payload.Length != length)
                throw new InvalidDataException("Incomplete packet payload.");

            bool synced = reader.ReadBoolean();
            bool hasTick = reader.ReadBoolean();

            SimulationTick? tick = null;

            if (hasTick)
            {
                RequireRemaining(reader, 8);
                tick = reader.ReadUInt64();
            }

            if (reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException("Unexpected trailing packet data.");

            //byte[] decompressed = isCompressed ? payload.Decompress() : payload;
       

            byte[] decompressed = isCompressed
                ? payload.Decompress(Network.MaxDecompressedPacketSize)
                : payload;
            var r = new BinaryReader(new MemoryStream(decompressed));

            return new Packet(id, type, length, payload)
            {
                Reliability = sendType,
                Decompressed = decompressed,
                OrderedReliableID = orderReliableseq,
                Tick = tick,
                Synced = synced,
                Reader = r,
                PacketReader = new DataReader(r)
            };
        }
        //static public Packet Read(byte[] data)
        //{
        //    using BinaryReader reader = new(new MemoryStream(data));
        //    long orderReliableseq = 0;
        //    long id = reader.ReadInt64();
        //    ReliabilityType sendType = (ReliabilityType)reader.ReadInt32(); //read and write sendtype as 2 bits
        //    if (sendType == ReliabilityType.OrderedReliable)
        //        orderReliableseq = reader.ReadInt64();
        //    PacketType type = (PacketType)reader.ReadByte();

        //    bool isCompressed = reader.ReadBoolean();
        //    int length = reader.ReadInt32();
        //    byte[] payload = reader.ReadBytes(length);
        //    byte[] decompressed = isCompressed ? payload.Decompress() : payload; // TODO: FIX: i already have a decompressed payload and i still deserialize everything when handling packets???
        //    bool synced = reader.ReadBoolean();
        //    //double tick = reader.ReadDouble();
        //    var hasTick = reader.ReadBoolean();
        //    var tick = (SimulationTick?)(hasTick ? reader.ReadUInt64() : null);
        //    //long tick = reader.ReadInt64();
        //    var r = new BinaryReader(new MemoryStream(decompressed));
        //    return new Packet(id, type, length, payload)
        //    {
        //        Reliability = sendType,
        //        Decompressed = decompressed,
        //        OrderedReliableID = orderReliableseq,
        //        Tick = tick,
        //        Synced = synced,
        //        Reader = r,
        //        PacketReader = new DataReader(r)
        //    };
        //}
        static public Packet Create(PlayerData reciepient, PacketType type, byte[] data, ReliabilityType sendType = ReliabilityType.Unreliable)
        {
            return new Packet(reciepient.PacketSequenceIncrement, type, data.Length, data) { 
                Player = reciepient, 
                Reliability = sendType,
                OrderedReliableID = sendType == ReliabilityType.OrderedReliable ? reciepient.OrderedReliableSequence++ : 0
            };
        }
        static public Packet Create(long id, PacketType type, byte[] data)
        {
            return new Packet(id, type, data.Length, data);
        }
        static public Packet Create(long id, PacketType type, ReliabilityType sendType, byte[] data)
        {
            return new Packet(id, type, data.Length, data) { Reliability = sendType };
        }
        static public Packet Create(long id, PacketType type)
        {
            return new Packet(id, type, 0, new byte[] { });
        }
        
        public byte[] ToArray()
        {
            var mem = new MemoryStream();
            using BinaryWriter w = GetWriter(mem);
            w.Write(this.ID);
            w.Write((int)this.Reliability);
            if (this.Reliability == ReliabilityType.OrderedReliable)
            {
                w.Write(this.OrderedReliableID);
            }
            w.Write((byte)this.PacketType);
            var isCompressed = this.Payload.Length >= Network.CompressionThreshold;
            byte[] final = isCompressed ? this.Payload.Compress() : this.Payload;
            //writer.Write(this.Payload.Length);
            //writer.Write(this.Payload);
            w.Write(isCompressed);
            w.Write(final.Length);
            w.Write(final);
            w.Write(this.Synced);
            w.Write(this.Tick.HasValue);
            if (this.Tick.HasValue)
                w.Write(this.Tick.Value);
            //return mem.ToArray();
            byte[] result = mem.ToArray();

            return result;
        }

        private static BinaryWriter GetWriter(MemoryStream mem)
        {
            return new BinaryWriter(mem);
        }

        public override string ToString()
        {
            //return "ID: " + this.ID + " / Type: " + this.PacketType + " / Size: " + this.Length + " / Attempts: " + Retries;
            return $"ID: {this.ID} / Tick: {this.Tick} / Type: {this.PacketType} / Size: {this.Length} / Attempts: {this.Retries}";
        }

        public void BeginSendTo(Socket socket, EndPoint ip)
        {
            this.BeginSendTo(socket, ip, ar => { });
        }
        public void BeginSendTo(Socket socket, EndPoint ip, AsyncCallback callback)
        {
            this.RTT.Restart();
            byte[] array = this.ToArray();
            //$"UDP OUT: {array.Length:N0} bytes | Type: {this.PacketType} | Reliability: {this.Reliability} | Payload: {this.Length:N0} bytes".ToConsole();

            try
            {
                socket.BeginSendTo(array, 0, array.Length, SocketFlags.None, ip, a =>
                {
                    socket.EndSend(a);
                    callback(a);
                }, socket);
            }
            catch (ObjectDisposedException) { }
        }

        static public void Send(long id, PacketType type, byte[] payload, Socket socket, EndPoint remoteIP)
        {
            Create(id, type, payload).BeginSendTo(socket, remoteIP);
        }
        public virtual void Send(Socket socket, EndPoint remoteIP)
        {
            Network.Serialize(this.Write).Send(this.ID, this.PacketType, socket, remoteIP);
        }

        public virtual void Write(IDataWriter w) { }

        public virtual void Read(INetEndpoint net, byte[] data) { }
        public virtual void Read(INetEndpoint net, BinaryReader r) { }
    }
}
