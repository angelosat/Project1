using Project1.Core.AI;
using Project1.Core.Animations;
using Project1.Core.Components;
using Project1.Core.Entities.Actors;
using Project1.Core.Entities.Stats;
using Project1.Core.Graphics.Particles;
using Project1.Core.Interactions;
using Project1.Core.Legacy.Crafting;
using Project1.Core.Mood;
using Project1.Core.Simulation.Physics;
using Project1.Core.Systems.Abilities;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Equipment;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.MentalState;
using Project1.Core.Systems.Needs;
using Project1.Core.Systems.Plants;
using Project1.Core.Systems.Recipes;
using Project1.Core.Systems.Relationships;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;
using Project1.Framework;

namespace Project1.Core.Entities
{
    [EnsureStaticCtorCall]
    public class EntityCompDefOf
    {
        public static readonly EntityCompDef DefComp = new("Def", typeof(DefComponent));
        public static readonly EntityCompDef Transform = new("Transform", typeof(TransformComp));
        public static readonly EntityCompDef Physics = new("Physics", typeof(PhysicsComp));
        public static readonly EntityCompDef Skills = new("Skills", typeof(SkillsComp));
        public static readonly EntityCompDef Needs = new("Needs", typeof(NeedsComp));
        public static readonly EntityCompDef Ownership = new("Ownership", typeof(OwnershipComponent));
        public static readonly EntityCompDef Stats = new("Stats", typeof(StatsComp));
        public static readonly EntityCompDef Attributes = new("Attributes", typeof(AttributesComp));
        public static readonly EntityCompDef Resources = new("Resources", typeof(ResourcesComp));
        public static readonly EntityCompDef Work = new("Work", typeof(WorkComponent));
        public static readonly EntityCompDef AI = new("AI", typeof(AIComp));
        public static readonly EntityCompDef Tool = new("Tool", typeof(ToolComp));
        public static readonly EntityCompDef Plant = new("Plant", typeof(PlantComponent));
        public static readonly EntityCompDef Sprite = new("Sprite", typeof(SpriteComp));
        public static readonly EntityCompDef Haul = new("Haul", typeof(HaulComponent));
        public static readonly EntityCompDef Inventory = new("Inventory", typeof(InventoryComp));
        public static readonly EntityCompDef Possessions = new("Possesions", typeof(PossessionsComponent));
        public static readonly EntityCompDef Mobile = new("Mobile", typeof(MobileComp));
        public static readonly EntityCompDef Mood = new("Mood", typeof(MoodComp));
        public static readonly EntityCompDef Gear = new("Gear", typeof(GearComp));
        public static readonly EntityCompDef Effects = new("Effects", typeof(EffectsComp));
        public static readonly EntityCompDef Personality = new("Personality", typeof(PersonalityComp));
        public static readonly EntityCompDef Npc = new("Npc", typeof(NpcComponent));
        public static readonly EntityCompDef Seed = new("Seed", typeof(SeedComponent));
        public static readonly EntityCompDef Consumable = new("Consumable", typeof(ConsumableComp));
        public static readonly EntityCompDef UnfinishedItem = new("UnfinishedItem", typeof(UnfinishedItemComp));
        public static readonly EntityCompDef Blood = new("Blood", typeof(BloodComponent));
        public static readonly EntityCompDef Bomb = new("Bomb", typeof(BombComponent));
        public static readonly EntityCompDef Block = new("Block", typeof(BlockingComponent));
        public static readonly EntityCompDef Equip = new("Equip", typeof(EquipmentComp));
        public static readonly EntityCompDef Particles = new("Particles", typeof(ParticlesComponent));
        public static readonly EntityCompDef Tree = new("Tree", typeof(TreeComponent));
        public static readonly EntityCompDef Relationships = new("Relationships", typeof(RelationshipsComp));
        public static readonly EntityCompDef Biology = new("Biology", typeof(BiologyComp));
        public static readonly EntityCompDef MentalState = new("MentalState", typeof(MentalStateComp));
        public static readonly EntityCompDef Abilities = new("Abilities", typeof(AbilitiesComp));
        public static readonly EntityCompDef Spells = new("Spells", typeof(SpellsComp));
        public static readonly EntityCompDef Recipes = new("Recipes", typeof(RecipesComp));
        public static readonly EntityCompDef Ingredient = new("Ingredient", typeof(EntityComp_Ingredient));
        static EntityCompDefOf()
        {
            Def.Register(typeof(EntityCompDefOf));
        }
    }
}
