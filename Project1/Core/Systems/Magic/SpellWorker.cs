using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Resources;
using System;

namespace Project1.Core.Systems.Magic;
public sealed class SpellWorker_RestoreHealth() : SpellWorker_RestoreResource(ResourceDefOf.Health);
public abstract class SpellWorker_RestoreResource(ResourceDef resource) : SpellWorker
{
    readonly ResourceDef Resource = resource;
    public override void Cast(Actor caster, InteractionTarget target)
    {
        var targetActor = target.Object as Actor;
        var placeholderMagnitude = 50;
        var placeholderManaCost = 10;
        throw new NotImplementedException();
        ResourcesSystem.ApplyDelta(targetActor, this.Resource, placeholderMagnitude);
        ResourcesSystem.ApplyDelta(caster, this.Resource, -placeholderMagnitude);
        //targetActor.Resources.ApplyDelta(this.Resource, placeholderMagnitude);
        //caster.Resources.ApplyDelta(this.Resource, -placeholderManaCost);
    }
}
//public sealed class SpellWorker_FortifyHealth() : SpellWorker_FortifyResource(ResourceDefOf.Health);
//public abstract class SpellWorker_FortifyResource(ResourceDef resource) : SpellWorker
//{
//    readonly ResourceDef Resource = resource;
//    public override void Cast(Actor caster, InteractionTarget target)
//    {
//        var targetActor = target.Object as Actor;
//        var effect = new EntityEffectRuntime(def: EffectDefOf.ResourceFortify,
//                                             target: ResourceDefOf.Health,
//                                             budget: Ticks.FromHours(1),
//                                             ticksPerUnit: 1);
//        targetActor.Effects.Apply(effect);
//    }
//}


public sealed class SpellWorker_Null : SpellWorker
{
    public override void Cast(Actor caster, InteractionTarget target)
    {
        
    }
}

public abstract class SpellWorker
{
    public abstract void Cast(Actor Caster, InteractionTarget Target);


}
