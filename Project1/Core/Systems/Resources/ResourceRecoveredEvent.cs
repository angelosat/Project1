using Project1.Core.Events;
using Project1.Core.Simulation;

#nullable enable

namespace Project1.Core.Systems.Resources;

internal record struct ResourceRecoveredEvent(StaticWorld World, EntityRefId EntityId, ResourceDef Resource, EntityRefId SourceId) : IWorldEvent;
