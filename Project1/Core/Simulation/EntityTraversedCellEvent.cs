using Project1.Core.Entities;
using Project1.Framework;
using Project1.Framework.Events;

namespace Project1.Core.Simulation;

internal record struct EntityTraversedCellEvent(Entity Entity, IntVec3 PreviousCell, IntVec3 NextCell) : IEventPayload;
