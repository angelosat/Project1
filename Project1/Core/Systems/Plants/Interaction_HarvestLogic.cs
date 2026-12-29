using Project1.Core.Interactions;

namespace Project1.Core.Systems.Plants;

sealed class Interaction_HarvestLogic : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal override bool CanPerform(InteractionContext ctx)
    {
        var plant = ctx.Target.Object;
        if (plant.Map != ctx.Actor.Map)
            return false;
        if (!plant.TryGetComponent<PlantComponent>(out var comp))
            throw new System.Exception();
        if (!comp.IsHarvestable)
            return false;
        return true;
    }
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Context.Actor;
        if (actor.Net.IsClient)
            return;
        var plant = i.Context.Target.Object;
        if (!plant.TryGetComponent<PlantComponent>(out var comp))
            throw new System.Exception();
        //if (target.Object is not Plant plant)
        //    throw new System.Exception();
        //plant.PlantComponent.Harvest(actor);
        if(!comp.IsHarvestable)
            throw new System.Exception();
        comp.HarvestBy(actor);
    }
}
