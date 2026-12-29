using Project1.Core.Entities.Actors;
using Project1.Framework.Events;

namespace Project1.Core.Interactions;

internal record struct InteractionProgressEvent(Actor Actor, int WorkAmount) : IEventPayload { }
internal record struct InteractionNextSwingSpeedEvent(Actor Actor, float Speed) : IEventPayload { }
internal record struct InteractionStoppedEvent(Actor Actor) : IEventPayload { }
