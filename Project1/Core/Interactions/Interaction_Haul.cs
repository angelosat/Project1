using Project1.Core.Systems.Inventory;
using Project1.Framework;
using System.Diagnostics;

namespace Project1.Core.Interactions;

sealed class Interaction_Haul : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Context.Actor;
        if (actor.Net.IsClient) 
            return;
        var target = i.Context.Target;
        var count = i.Context.Count;
        long start = Stopwatch.GetTimestamp();
        InventorySystem.Carry(actor, target.Entity!, count);
        double elapsedMs =
    (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

        $"InventorySystem.Carry took {elapsedMs:F3} ms".ToConsole();
    }
}
