using Microsoft.Xna.Framework;
using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using Project1.Core.Simulation;
using Project1.Core.Systems.Doors;
using Project1.Core.Systems.Interactions;
using Project1.Core.Systems.Personality;
using Project1.Framework;
using System;
using System.Linq;

namespace Project1.Core.AI.Behaviors.Pathing;

sealed class BehaviorResolveDoors : Behavior
{
    public override object Clone()
    {
        throw new NotImplementedException();
    }
    public override BehaviorState Tick(Actor actor, AIState state)
    {
        var actorBox = actor.Physics.NextAABB;
        var relevantDoors = DoorSystem.DoorsOccupiedBy(actor);

        foreach (var door in relevantDoors.ToArray())
        {
            var doorBox = DoorSystem.GetBBox(door);

            if (actorBox.Intersects(doorBox))
                continue;

            DoorSystem.Exiting(actor, door);

            if (!door.CanClose())
                continue;

            if (!DecideClose(actor))
            {
                $"{actor} left the door open".ToConsole();
                actor.World.Events.Post(new ActorLeftDoorOpenEvent(actor.World as StaticWorld, actor.RefId, door.Parent.OriginGlobal));
                continue;
            }
         
            InteractionSystem.Perform(actor,
                                      InteractionDefOf.ToggleDoor,
                                      new InteractionTarget(actor.Map, door.Parent.OriginGlobal));
        }

        if (TryUnstuck(actor))
            return BehaviorState.Fail;

        return this.HandleByBounds(actor);
    }

    static bool DecideClose(Actor actor)
    {
        float thoughtfulness = actor[TraitDefOf.Thoughtfulness];
        float closeChance = MathHelper.Lerp(0.1f, 0.9f,
            (thoughtfulness + 100f) / 200f);
        var rand = actor.World.Random;
        var roll = rand.NextSingle();
        return roll < closeChance;
    }
    private BehaviorState HandleByBounds(Actor actor)
    {
        var map = actor.Map;

        var relevantDoors = DoorSystem.GetDoorsIntersecting(actor);
        var traversingDoors = DoorSystem.DoorsOccupiedBy(actor);

        foreach (var door in relevantDoors)
        {
            if (traversingDoors.Contains(door))
                continue;

            DoorSystem.Traversing(actor, door);

            if (!door.IsOpen)
                InteractionSystem.Perform(
                    actor,
                    InteractionDefOf.ToggleDoor,
                    new InteractionTarget(map, door.Parent.OriginGlobal));

            return BehaviorState.Fail;
        }

        return BehaviorState.Fail;
    }
    static bool TryUnstuck(Actor parent)
    {
        var relevantDoors = DoorSystem.DoorsOccupiedBy(parent);
        foreach (var door in relevantDoors)
        {
            if (!door.IsOpen)
            {
                InteractionSystem.Perform(parent, InteractionDefOf.ToggleDoor, new InteractionTarget(parent.Map, door.Parent.OriginGlobal));
                return true;
            }
        }
        return false;
    }
}
