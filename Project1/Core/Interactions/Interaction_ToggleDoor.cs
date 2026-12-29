using Project1.Core.Blocks.Doors;

namespace Project1.Core.Interactions;

sealed class Interaction_ToggleDoor : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.Instant;
    internal override void OnStart(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        var target = ctx.Target;
        BlockDoor.Toggle(actor.Map, target.Global);
    }
}
