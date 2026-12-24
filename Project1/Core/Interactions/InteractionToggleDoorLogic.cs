using Project1.Core.Blocks.Doors;

namespace Project1.Core.Interactions;

class InteractionToggleDoorLogic : InteractionWorker
{
    internal override void OnStart(Interaction i)
    {
        var ctx = i.Context;
        var actor = ctx.Actor;
        var target = ctx.Target;
        BlockDoor.Toggle(actor.Map, target.Global);
    }
}
