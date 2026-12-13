using Project1.Core.AI.MetaRoles;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using System;
using System.Linq;

namespace Project1.Core.Systems.Factions;

internal class WorldComp_Factions : WorldComp
{

    const int BanditFactionCapacity = 3;

    FactionId ColonyId, AdventurersId, BanditsId;

    public WorldComp_Factions(WorldBase world) : base(world)
    {
        Initialize();
        //world.Events.ListenTo<EntityRegisteredEvent>(OnEntityRegistered);
        world.Events.ListenTo<EntityRegisteredNewEvent>(OnEntityRegistered);
    }

    void AddToFaction(Actor actor, FactionId factionId)
    {
        actor.FactionId = factionId;
        // TODO: remove from old faction
        var faction = this.World.FactionRegistry[factionId];
        if (faction.Def == FactionDefOf.Adventurers)
            AdventurerCount++;
        else if (faction.Def == FactionDefOf.Bandits)
            BanditCount++;
        faction.AddMember(actor);
    }

    private void EnsureBanditFactionCount()
    {
        var count = this.World.FactionRegistry.Values.Count(f => f.Def == FactionDefOf.Bandits);
        for (var i = count; i < BanditFactionCapacity; i++)
        {
            var bandits = this.GenerateFaction(FactionDefOf.Bandits);
            SetRelation(this.Colony, bandits, -100);
            SetRelation(this.Adventurers, bandits, -100);
        }
    }

    FactionId? GetFactionForRole(RoleMetaDef role)
    {
        if (role == RoleMetaDefOf.TownMember)
            return this.ColonyId;
        if (role == RoleMetaDefOf.Adventurer)
            return this.AdventurersId;
        if (role == RoleMetaDefOf.Npc)
            return this.BanditsId;
        return null;
    }

    private void OnEntityRegistered(EntityRegisteredNewEvent e)
    {
        var entity = e.World.Resolve(e.EntityId);
        if (entity is not Actor actor)
            return;
        var faction = this.GetFactionForRole(actor.AI.Meta.Def);
        AddToFaction(actor, faction.Value);
    }

    static void SetRelation(Faction first, Faction second, float value)
    {
        first.Relations[second.Id] = value;
        second.Relations[first.Id] = value;
    }

    Faction Adventurers => this.World.FactionRegistry[this.AdventurersId];

    Faction Bandits => this.World.FactionRegistry[this.BanditsId];

    Faction Colony => this.World.FactionRegistry[this.ColonyId];

    FactionId NextFactionId => ++field;

    //internal override void EnsureInitialized()
    void Initialize()
    {
        if (this.ColonyId == FactionId.Null)
            this.ColonyId = this.GenerateFaction(FactionDefOf.Colony).Id;
        if (this.AdventurersId == FactionId.Null)
            this.AdventurersId = this.GenerateFaction(FactionDefOf.Adventurers).Id;
        if (this.BanditsId == FactionId.Null)
        {
            var bandits = this.GenerateFaction(FactionDefOf.Bandits);
            this.BanditsId = bandits.Id;
            SetRelation(this.Colony, bandits, -100);
            SetRelation(this.Adventurers, bandits, -100);
        }
    }

    internal override void Scan(Entity entity)
    {
        if (entity is not Actor actor)
            return;
        if (this.World.FactionRegistry.Values.Any(f => f.IsMember(actor)))
            return;
        // TODO repair faction members here?
        var metaRole = actor.AI.Meta.Def;
        var factionId = this.GetFactionForRole(metaRole);
        if (factionId.HasValue && factionId != FactionId.Null)
            this.AddToFaction(actor, factionId.Value);
    }

    public Faction GenerateFaction(FactionDef def)
    {
        var id = NextFactionId;
        var name = $"Faction {id}";
        var faction = new Faction(def, id, name);
        this.World.FactionRegistry.Add(faction.Id, faction);
        return faction;
    }

    public int AdventurerCount { get; private set; }

    public int BanditCount { get; private set; }
}
