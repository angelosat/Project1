using Project1.Core.Entities;
using Project1.Framework;
using Project1.Framework.Events;
using System.Collections.Generic;

namespace Project1.Core.Towns.Zones
{
    public record struct PlayerAddingZoneEvent(ZoneDef Def, ZoneId ZoneId, MapId MapId, IntVec3 Begin, IntVec3 End, bool IsRemoval) : IEventPayload { }
    public record struct PlayerDeletingZoneEvent(Zone Zone) : IEventPayload { }
    public record struct ZoneCreatedEvent(Zone Zone) : IEventPayload { }
    public record struct ZoneDeletedEvent(Zone Zone) : IEventPayload { }
    public record struct ZoneCellsChangedEvent(List<(Zone zone, IntVec3 cell)> Added, List<(Zone zone, IntVec3 cell)> Removed) : IEventPayload { }
    internal record struct EntityEnteredZoneEvent(Entity Entity, Zone Zone) : IEventPayload { }
    internal record struct EntityExitedZoneEvent(Entity Entity, Zone Zone) : IEventPayload { }
}
