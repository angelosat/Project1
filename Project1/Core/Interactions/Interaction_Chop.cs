using Project1.Core.Systems.Plants;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Towns.Designations;

namespace Project1.Core.Interactions;

sealed class Interaction_Chop : InteractionWorker<Interaction_Chop.Context>
{
    internal override IInteractionController Controller => InteractionControllers.External;
    protected override void ApplyWork(Context ctx, int workAmount)
    {
        if (ctx.Actor.Net.IsClient)
            return;
        ctx.HitPoints.ApplyDelta(-workAmount, ctx.Actor);
    }
    protected override bool CanFinish(Context ctx) => this.CanPerform(ctx);
    protected override bool CanPerform(Context ctx)
    {
        var plantTarget = ctx.Target;
        if (plantTarget.Object.Map != ctx.Actor.Map)
            return false;
        if (!ctx.Actor.Map!.Town.DesignationManager.IsDesignation(plantTarget, DesignationDefOf.Chop))
            return false;
        return true;
    }
    protected override bool WillFinish(Context ctx, int workAmount) => ctx.HitPoints.Value - workAmount <= 0;

    internal sealed class Context : InteractionContext
    {
        PlantComponent _plantComp;

        public IResourceView HitPoints => field ??= this.Target.Object.Resources.View(ResourceDefOf.HitPoints);
        public PlantComponent PlantComp => this._plantComp ??= this.Target.Object.GetComponent<PlantComponent>();
        public override float ProgressBarPercentage => 1 - this.HitPoints.Percentage;
        public override SkillDef? Skill => SkillDefOf.Plantcutting;
    }
}
