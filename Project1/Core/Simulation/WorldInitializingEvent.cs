using Project1.Core.Events;

namespace Project1.Core.Simulation;

internal record struct WorldInitializingEvent(StaticWorld World) : IWorldEvent;