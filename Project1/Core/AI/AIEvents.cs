using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Reservations;
using Project1.Core.World.Frontiers;
using Project1.Framework.Events;

namespace Project1.Core.AI;

public record struct AILocationDecisionEvent(Actor Actor, FrontierDef Frontier) : IEventPayload { }
public record struct AILogEntryEvent(Actor Actor, string Text) : IEventPayload { }
public record struct ReservationInvalidatedEvent(Reservation Reservation) : IEventPayload { }
public record struct ActorPlanAssignedEvent(Actor Actor, Behavior Behavior) : IEventPayload { }
