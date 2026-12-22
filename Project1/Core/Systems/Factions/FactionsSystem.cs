using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Relationships;
using Project1.Framework;
using System;

namespace Project1.Core.Systems.Factions;

[EnsureStaticCtorCall]
static class FactionsSystem
{
    static FactionsSystem()
    {
        Registry.RegisterActorTab("Relationships", typeof(RelationshipsCompGui));
    }

    extension(Actor actor)
    {
            public Faction Faction => actor.FactionId.HasValue ? actor.World.GetFaction(actor.FactionId.Value) : null;
    }

    static public bool AreEnemies(Actor first, Actor second)
    {
        var thisFaction = first.Faction;

        if (!second.FactionId.HasValue)
            return false;

        var relationship = thisFaction.GetRelation(second.FactionId.Value);
        return relationship < 0;
    }

    public static bool AreEnemies(Faction faction1, Faction faction2)
    {
        if (faction1 == faction2)
            throw new Exception();
        //if (faction1.Def == FactionDefOf.Bandits || faction2.Def == FactionDefOf.Bandits)
        //    return true;
        return faction1.GetRelation(faction2.Id) < 0;
    }

    extension(Actor actor)
    {
        public bool IsEnemy(Actor other) => AreEnemies(actor, other);
        public bool IsTownMember => actor.Faction.Def == FactionDefOf.Colony;
    }
}
