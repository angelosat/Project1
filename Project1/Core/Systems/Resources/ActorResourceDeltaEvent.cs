using Project1.Core.Entities.Actors;
using Project1.Framework.Events;
using System;

#nullable enable

namespace Project1.Core.Systems.Resources
{
    internal record struct ActorResourceDeltaEvent(Actor Actor, ResourceDef Resource, int Delta) : IEventPayload;
}
