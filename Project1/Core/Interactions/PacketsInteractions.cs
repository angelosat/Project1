using Project1.Core.Entities.Actors;
using Project1.Core.Networking;
using Project1.Framework;

namespace Project1.Core.Interactions;

[EnsureStaticCtorCall]
internal static class PacketsInteractions
{
    static readonly PacketId _pStop, _pProgress, _pSpeed;
    static PacketsInteractions()
    {
        _pStop = Registry.PacketHandlers.Register(OnInteractionStopped);
        _pProgress = Registry.PacketHandlers.Register(OnInteractionProgress);
        _pSpeed = Registry.PacketHandlers.Register(OnInteractionSpeed);
        //Registry.MapEventHooksServer.Register<InteractionStoppedEvent>(SendInteractionStopped);
        Registry.MapEventHooksServer.Register<InteractionProgressEvent>(SendInteractionProgress);
        Registry.MapEventHooksServer.Register<InteractionNextSwingSpeedEvent>(SendInteractionNextSwingSpeed);
    }

    private static void OnInteractionFinished(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var actor = client.World.Resolve<Actor>(r.ReadInt32());
        actor.Work.Interaction.OnResult(true);
    }
    private static void SendInteractionNextSwingSpeed(InteractionNextSwingSpeedEvent e)
    {
        Server.Instance.BeginPacket(_pSpeed)
           .Write(e.Actor.RefId)
           .Write(e.Speed);
    }
    private static void SendInteractionProgress(InteractionProgressEvent e)
    {
        Server.Instance.BeginPacket(_pProgress)
           .Write(e.Actor.RefId)
           .Write(e.WorkAmount);
    }
    private static void OnInteractionProgress(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var actor = client.World.Resolve<Actor>(r.ReadInt32());
        var progress = r.ReadInt32();
        actor.Work.Interaction.AddWork(progress);
    }
    private static void OnInteractionSpeed(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var actor = client.World.Resolve<Actor>(r.ReadInt32());
        var speed = r.ReadSingle();
        actor.Work.Interaction.SetNextSwingSpeed(speed);
    }
    private static void SendInteractionStopped(InteractionStoppedEvent e)
    {
        Server.Instance.BeginPacket(_pStop)
            .Write(e.Actor.RefId);
    }

    private static void OnInteractionStopped(NetEndpoint endpoint, Packet packet)
    {
        var client = endpoint as Client;
        var r = packet.PacketReader;
        var actor = client.World.Resolve<Actor>(r.ReadInt32());
        actor.Work.Stop();
    }
}
