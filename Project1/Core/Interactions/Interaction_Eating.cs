using Project1.Core.Entities;
using Project1.Core.Systems.Needs;

namespace Project1.Core.Interactions;

sealed class Interaction_Eating : InteractionWorker 
{
    internal override IInteractionController Controller => InteractionControllers.Timed;
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Context.Actor;
        if (actor.Net.IsClient) return;
        var foodItem = i.Context.Target.Object as Entity;
        //var foodEffects = foodItem.GetComponent<ConsumableComponent>().EffectsNew;
        //foreach (var f in foodEffects)
        //    actor.Effects.Apply(f);
        HungerUtility.ActorDigesting(actor, foodItem);
    }
}
