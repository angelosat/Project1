using Project1.Core.AI;
using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Needs;
using Project1.Core.Systems.Personality;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using System.Collections.Generic;

namespace Project1.Core.Entities.Actors;

public sealed class ActorDnaDef(string name) : Def(name)
{
    public NeedDef[] Needs;
    public AttributeDef[] Attributes;
    public SkillDef[] Skills;
    public TraitDef[] Traits;
    public ResourceDef[] Resources;
    public GearSlotDef[] Gear;
    public MaterialTypeDef[] Diet;
    public Behavior Behavior;

    public IEnumerable<EntityComp.Spec> GenerateSpecs()
    {
        yield return new NeedsComp.Spec(Needs);
        yield return new AttributesComp.Spec(Attributes);
        yield return new ResourcesComp.Spec(Resources);
        yield return new GearComp.Spec(Gear);
        yield return new SkillsComp.Spec(Skills);
        yield return new PersonalityComp.Spec(Traits);
        yield return new AIComp.Spec(Behavior);
    }
}
