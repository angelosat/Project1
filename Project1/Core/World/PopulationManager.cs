using Project1.Core.AI.MetaRoles;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Networking;
using Project1.Core.Simulation;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Encounters;
using Project1.Core.Systems.Entities;
using Project1.Core.Systems.Factions;
using Project1.Core.Systems.Gear;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Quality;
using Project1.Core.Systems.Resources;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Tools;
using Project1.Core.Towns;
using Project1.Core.Towns.AI.Needs;
using Project1.Core.UI;
using Project1.Core.UI.Hud;
using Project1.Core.World.Frontiers;
using Project1.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Project1.Core.World;

public sealed class PopulationManager : Inspectable, ISaveable, ISerializable
{
    const int InitialApproval = 50;
    //const int TargetCount_Adventurers = 10, TargetCount_Bandits = 8;
    const int 
        TargetCount_Adventurers = 0, 
        TargetCount_Bandits = 0;
    const float TickRate = 1 / 3f, InitialChance = .05f, VisitChanceBaseRate = .001f;// 2 seconds per tick //1 tick per second 
    const int WorldPopulationCap = 0;// 6;//3;//1;//0;//6;

    Control _gui;
    bool Populated;
    readonly Scheduler Schedule = new(Ticks.FromMinutes(1));

    int TickCount = (int)(Ticks.PerSecond / TickRate);
    readonly HashSet<int> Undiscovered = [];
    readonly ObservableCollection<WorldInhabitantView> WorldInhabitants = [];
    public readonly StaticWorld World;

    public PopulationManager(StaticWorld world)
    {
        this.World = world;
        world.Events.ListenTo<EntityDisposedEvent>(OnEntityDisposed);
        //world.Events.ListenTo<EntityRegisteredEvent>(OnEntityRegistered);
        world.Events.ListenTo<EntityRegisteredNewEvent>(OnEntityRegistered);
    }

    RoleMetaDef? ChooseRole()
    {
        if (this.World.Factions.AdventurerCount < TargetCount_Adventurers)
        {
            return RoleMetaDefOf.Adventurer;
        }
        if (this.World.Factions.BanditCount < TargetCount_Bandits)
        {
            return RoleMetaDefOf.Npc;
        }
        return null;
    }
    ScrollableBoxNewNewNew CreateGui()
    {
        var box = new ScrollableBoxNewNewNew(200, UIManager.LargeButton.Height * 8, ScrollModes.Vertical);
        var list = new ListBoxObservable<WorldInhabitantView, Panel>(props =>
        {
            var npc = props.Actor;
            var manager = (FrontierManager)((StaticWorld)npc.World).Space;
            var btn = CreateInhabitantControlNew(box.Viewport.Width, npc, manager);
            btn.TooltipTargetFunc = () => npc;
            return btn;
        });

        Func<WorldInhabitantView, bool>
            filterUndiscovered = i => !i.Discovered,
            filterVisiting = i => i.Actor.Exists,
            filterAway = i => !i.Actor.Exists && i.Discovered;

        var filters = list.CreateFilters(("All", null), ("Visiting", filterVisiting), ("Away", filterAway), ("Unknown", filterUndiscovered));

        list.Bind(this.WorldInhabitants);
        box.AddControlsVertically(filters, list);
        return box;
    }

    private Panel CreateInhabitantControlNew(int width, Actor npc, FrontierManager manager)
    {
        var btnnew = new Panel() { AutoSize = true };// 0,0, BackgroundStyle.LargeButton.Right.Width, BackgroundStyle.LargeButton.Right.Height);
        var render = new PictureBox(npc.RenderIcon());
        var btnName = new LabelNew(npc);
        var health = npc.GetHealth();
        var w = 150;
        var barName = new BarNew(() => health.Max, () => health.Value, w, () => npc.Name)
        {
            LeftClickActionNew = _ => UIManager.ToggleUnique<SelectionDetailsGui>(npc)
        };
        //var btnActivity = new LabelNew(() => $"{manager.GetStatusText(npc)}").InvalidateOn(manager.Notifier);
        var btnActivity = new LabelNew(() => $"{this.GetStatusText(npc)}").InvalidateOn(manager.Notifier);
        var actionsManager = this.World.Actions;
        var barActivity = actionsManager.GetActorControl(npc, w);
        var text = new GroupBox();
        text.AddControlsVertically(//btnName,
                                   barName,
                                   new LabelNew(() => npc.Faction.Def.LabelReadable),
                                   btnActivity,
                                   barActivity);
        btnnew.AddControlsHorizontally(render, text);
        return btnnew;
    }

    static void ForceVisitDepart(Actor actor)
    {
        var serverActor = Server.Instance.World.Resolve<Actor>(actor.RefId);
        var newPercentage = serverActor.Map == null ? 1f : 0;// 0 : 1f;
        serverActor.Needs.SetPercentage(AdventurerNeedsDefOf.Adventuring, newPercentage);
        serverActor.AI.Meta.LocationDecision.Reset();
        var debugmsg = $"{serverActor.Name}'s visit chance modifier set to 1";
        Server.Instance.ConsoleBox.Write(debugmsg);
        DebugConsole.Write(DebugConsole.Debug, debugmsg);
    }

    private Actor GenerateInhabitant(RoleMetaDef role)
    {
        var actor = ActorSystem.Create(ActorDnaDefOf.Npc, role);
        this.World.AllocateRefId(actor);
        var coins = ItemDefOf.Coins.Create().SetStackSize(500);
        var townscroll = ConsumableSystem.CreateScroll(SpellDefOf.Teleporting, MaterialDefOf.ShrubStem, QualitySystem.Random);
        var inventory = actor.Inventory;
        inventory.InsertAndClaim(coins);
        inventory.InsertAndClaim(townscroll);
        //var need = actor.GetNeed(AdventurerNeedsDefOf.Adventuring);
        //need.Value = this.World.Random.Next(0, 100);
        //actor.Needs.SetPercentage(NeedDefOf.Energy, .1f);
        actor.Attributes.Randomize();
        actor.Skills.Randomize();
        actor.Skills.SetLevel(SkillDefOf.Unarmed, 50);
        actor.Skills.SetLevel(SkillDefOf.Swords, 50);
        actor.Skills.SetLevel(SkillDefOf.Axes, 50);
        actor.Skills.SetLevel(SkillDefOf.Daggers, 50);
        actor.Skills.SetLevel(SkillDefOf.Maces, 50);

        //actor.Spellbook.Add(SpellDefOf.Healing);
        //actor.Spellbook.Add(SpellDefOf.Fireball);

        //actor.Resources.SetPercentage(ResourceDefOf.Health, .2f);

        //var damagedTool = ToolSystem.CreateRandom(this.World.Random, 1);
        //var damagedTool = ToolSystem.CreateRandomNew(this.World.Random);
        var damagedTool = ToolSystem.CreateRandom(GearSlotDefOf.Mainhand, this.World.Random);
        var gear = ToolSystem.CreateRandom(GearSlotDefOf.Chest, this.World.Random);
        damagedTool.Resources.SetPercentage(ResourceDefOf.Durability, .05f);
        inventory.InsertAndClaim(damagedTool);
        inventory.InsertAndClaim(gear);

        //foreach (var slot in actor.Gear.SlotDefs)
        //    if(ToolSystem.CreateRandom(slot, this.World.Random) is Entity item)
        //        inventory.InsertAndClaim(item);

        //var healPot = ConsumableSystem.Create(ConsumableDefOf.Potion, PotionSystem.GetMaterialRequired(EffectDefOf.RestoreResource, ResourceDefOf.Health), QualityDefOf.Common);
        //inventory.InsertAndClaim(healPot);
        var healPotNew = ConsumableSystem.Create(ConsumableDefOf.Potion, SpellDefOf.Healing, QualityDefOf.Common);
        //inventory.InsertAndClaim(healPotNew);

        //this.World.Register(actor);

        //foreach (var i in inventory.Items)
        //    i.SetOwnerNew(actor);

        return actor;
    }

    string GetStatusText(Actor actor)
    {
        //if (actor.IsIncapacitated)
        //    return $"Incapacitated";
        //if(this.World.Combat.Get(actor) is CombatRuntime combat)
        //    return $"Fighting: {combat.GetOther(actor)}";
        if (actor.IsInCombat)
            return $"In Combat";
        return ((FrontierManager)this.World.Space).GetStatusText(actor);
    }

    void InitializeInhabitants()
    {
        for (int i = 0; i < WorldPopulationCap; i++)
        {
            var actor = GenerateInhabitant(RoleMetaDefOf.Adventurer);
            //this.World.Register(actor);
            EntitySystem.Register(actor, this.World);
            this.RegisterVisitor(actor);
        }
    }

    private void OnEntityDisposed(EntityDisposedEvent e)
    {
        if (e.Entity is Actor actor)
        {
            if (this.WorldInhabitants.FirstOrDefault(v => v.Actor == actor) is not WorldInhabitantView view)
                return;
            this.WorldInhabitants.Remove(view);
            this.WorldPopulationCount--;
        }

    }
    private void OnEntityRegistered(EntityRegisteredNewEvent e)
    {
        var entity = e.World.Resolve(e.EntityId);
        if (entity is not Actor actor)
            return;
        if (this.WorldInhabitants.FirstOrDefault(v => v.Actor == actor) is WorldInhabitantView existing)
            throw new Exception();
        this.WorldInhabitants.Add(new(actor));
        this.WorldPopulationCount++;
        this.Undiscovered.Add(actor.RefId);
    }
    

    private Actor? PopulateRuntime()
    {
        var net = this.World.Net;
        if (!net.IsServer)
            return null;
        //if (net.IsServer && this.WorldPopulationCount < WorldPopulationCap)
        if (this.ChooseRole() is RoleMetaDef role)
        {
            var actor = GenerateInhabitant(role);
            //this.World.Register(actor);
            EntitySystem.Register(actor, this.World);
            var chosenPlace = this.World.PlaceAtRandom(actor);
            actor.AI.Meta.SetTargetFrontier(chosenPlace);
            net.Report($"{actor.Name} created and placed at {chosenPlace.LabelReadable}");
            return actor;
        }
        return null;
    }

    private void RegisterVisitor(Actor actor)
    {
        var props = new WorldInhabitantView(this.World, actor, InitialChance, InitialApproval) { OffsiteArea = FrontierDefOf.Forest };
        this.WorldInhabitants.Add(props);
    }

    internal IEnumerable<WorldInhabitantView> GetVisitorProperties()
    {
        foreach (var v in this.WorldInhabitants)
            yield return v;
    }

    internal WorldInhabitantView GetVisitorProperties(Actor actor)
    {
        return this.WorldInhabitants.FirstOrDefault(v => v.Actor == actor);
    }

    internal void Initialize()
    {
        this.InitializeInhabitants();
    }

    internal void OnTargetSelected(IUISelection info, ISelectable selected)
    {
    }

    internal void OnTargetSelected(SelectionManager info, ISelectable selected)
    {
    }

    public IEnumerable<WorldInhabitantView> Find(Func<WorldInhabitantView, bool> pred)
    {
        foreach (var v in this.WorldInhabitants.Where(pred))
            yield return v;
    }

    public void ResolveReferences()
    {
        this.WorldPopulationCount = 0;
        var allActors = this.World.GetEntities<Actor>();
        foreach (var actor in allActors)
        {
            this.WorldInhabitants.Add(new WorldInhabitantView(actor));
            this.WorldPopulationCount++;
        }
    }

    public void Tick()
    {
        if (this.Schedule.OnSchedule(this.World.CurrentTick))
            this.PopulateRuntime();
    }

    public IEnumerable<WorldInhabitantView> AllActors => this.WorldInhabitants;

    public Control Gui => this._gui ??= this.CreateGui();
    public int WorldPopulationCount { get; private set; }

    #region ISaveable implementations

    public SaveTag Save(string name = "")
    {
        var tag = new SaveTag(SaveTag.Types.Compound, name);
        this.Populated.Save(tag, "Populated");
        this.TickCount.Save(tag, "Tick");
        this.Undiscovered.Save(tag, "Undiscovered");
        return tag;
    }

    public ISaveable Load(SaveTag tag)
    {
        this.Populated.TryLoad(tag, "Populated");
        this.TickCount.TryLoad(tag, "Tick");
        this.Undiscovered.TryLoad(tag, "Undiscovered");
        return this;
    }
    #endregion
    #region ISerializable implementations
    public void Write(IDataWriter w)
    {
        w.Write(this.Undiscovered);
    }

    public ISerializable Read(IDataReader r)
    {
        this.Undiscovered.Read(r);
        return this;
    }
    #endregion
}
