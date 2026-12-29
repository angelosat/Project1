using Project1.Core.Entities;

namespace Project1.Core.Interactions;

sealed class Interaction_EquipLogic : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal override void OnSuccess(Interaction i)
    {
        var a = i.Context.Actor;
        if (a.Net.IsClient)
            return;
        var t = i.Context.Target;
        a.Gear.EquipToggle(t.Object as Entity);
    }
}
