using Project1.Framework;
using Project1.Core.AI.Behaviors;
using Project1.Core.AI.Behaviors.NodeTypes;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Alchemy;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Personality;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Needs;

namespace Project1.Core.Entities.Actors;

[EnsureStaticCtorCall]
public class ActorDnaDefOf
{
    public static readonly ActorDnaDef Npc = new("Npc")
    {
        Needs = [
            NeedDefOf.Energy,
            NeedDefOf.Hunger,
            NeedDefOf.Comfort,
            NeedDefOf.Social ],
        Attributes = [
            AttributeDefOf.Strength,
            AttributeDefOf.Intelligence,
            AttributeDefOf.Dexterity,
            AttributeDefOf.Perception,],
        Resources = [
            ResourceDefOf.Health,
            ResourceDefOf.Mana,
            ResourceDefOf.Stamina,
            ResourceDefOf.Patience],
        Skills = [
            SkillDefOf.Digging,
            SkillDefOf.Mining,
            SkillDefOf.Smithing,
            SkillDefOf.Scribing,
            SkillDefOf.Scouting,
            SkillDefOf.Melee,
            SkillDefOf.Construction,
            SkillDefOf.Cooking,
            SkillDefOf.Tinkering,
            SkillDefOf.Argiculture,
            SkillDefOf.Carpentry,
            SkillDefOf.Crafting,
            SkillDefOf.Plantcutting,
            SkillDefOf.Social,
            SkillDefOf.Exploration,
            AlchemyDefOf.Skill,
            SkillDefOf.DisarmTraps,
            SkillDefOf.Unarmed,
            SkillDefOf.Swords,
            SkillDefOf.Daggers,
            SkillDefOf.Axes,
            SkillDefOf.Maces,
            SkillDefOf.Holy,
            SkillDefOf.Nature,
            SkillDefOf.Fire
            ],
        Gear = [
            GearSlotDefOf.Mainhand,
            GearSlotDefOf.Offhand,
            GearSlotDefOf.Head,
            GearSlotDefOf.Chest,
            GearSlotDefOf.Feet,
            GearSlotDefOf.Hands,
            GearSlotDefOf.Legs ],
        Traits = [
            TraitDefOf.Diligence,
            TraitDefOf.Focus,
            TraitDefOf.Temperament,
            TraitDefOf.Caution,
            TraitDefOf.Patience,
            TraitDefOf.Drive,
            TraitDefOf.Deliberation,
            TraitDefOf.Resilience,
            TraitDefOf.Manners,
            TraitDefOf.Selflessness,
            TraitDefOf.Sociability,
            TraitDefOf.Activity,
            TraitDefOf.Thoughtfulness],
        Diet = [
            MaterialTypeDefOf.Fruit,
            MaterialTypeDefOf.Flesh,
            //MaterialTypeDefOf.Fiber,
            ],
        Behavior = BehaviorPackageDefOf.Npc.Root.Clone() as Behavior
    };

    static ActorDnaDefOf()
    {
        Def.Register(typeof(ActorDnaDefOf));
    }
}
