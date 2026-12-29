using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework.Events;
using Project1.Framework.Serialization;

namespace Project1.Core.Interactions;

internal record struct InteractionProgressEvent(Actor Actor, int WorkAmount) : IEventPayload { }
internal record struct InteractionNextSwingSpeedEvent(Actor Actor, float Speed) : IEventPayload { }
internal record struct InteractionStoppedEvent(Actor Actor) : IEventPayload { }

[NetworkReplicate]
internal record struct InteractionStartingEvent(StaticWorld World,
                                                EntityRefId ActorId,
                                                InteractionDef InteractionDef,
                                                InteractionTarget Target,
                                                int Count)
    : IWorldEvent, IAuthoritative, ISerializableNewNew<InteractionStartingEvent>
{
    public static InteractionStartingEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            InteractionDef = r.ReadDef<InteractionDef>(),
            Target = InteractionTarget.Create(r),
            Count = r.ReadInt32()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.InteractionDef)
            .Write(this.Target)
            .Write(this.Count);
}

[NetworkReplicate]
internal record struct InteractionFinishingEvent(StaticWorld World, EntityRefId ActorId)
    : IWorldEvent, IAuthoritative, ISerializableNewNew<InteractionFinishingEvent>
{
    public static InteractionFinishingEvent Create(IDataReader r)
        => new()
        {
            ActorId = r.ReadEntityRefId(),
            //Success = r.ReadBoolean()
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId);
            //.Write(this.Success);
}

internal record struct InteractionResultEvent(Actor Actor, bool Success) : IEventPayload, IAuthoritative;
internal record struct InteractionContactEvent(Interaction Interaction) : IEventPayload, IAuthoritative;
internal record struct InteractionTickEvent(Interaction Interaction) : IEventPayload, IAuthoritative;
