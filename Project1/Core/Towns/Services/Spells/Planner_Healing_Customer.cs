using Project1.Core.AI;
using Project1.Core.AI.Behaviors;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Inventory;
using System.Diagnostics;
using System.Linq;

namespace Project1.Core.Towns.Services.Spells;

internal sealed class Planner_Healing_Customer : Planner
{
    protected override Plan TryPlan(Actor actor)
    {
        var map = actor.Map;
        var manager = map.Town.Spells;

        if (manager.TryGetRequestByTarget(actor, out var existing))
            return ResolveRequest(actor, existing);

        if (actor.IsHauling)
            return null;

        var cash = actor.Inventory.Count(ItemDefOf.Coins);

        var availableSpells = manager.GetAvailableSpells();
        var scored = availableSpells.Select(s => (tag: s, score: SpellSystem.Score(actor, s.Spell))).OrderByDescending(s => s.score);

        var (tag, score) = scored.FirstOrDefault(a => a.tag.Price <= cash);

        if(tag is not null)
            manager.Request(actor, tag.Spell);

        return null;
    }

    private static Plan ResolveRequest(Actor actor, ServiceRequest_Spell existing)
    {
        if (existing.Vendor == EntityRefId.Null)
            return null;

        var map = actor.Map;
     
        var caster = map.World.Resolve<Actor>(existing.Vendor);
        if (!actor.CanReachAndReserve(caster))
            return null;
        if (existing.IsPaidFor)
        {
            if (existing.IsCasterReady && !actor.IsHauling)
                return new Plan(TownServiceSpellsDefOf.PlanHealingSeek, caster) { ServiceRequest = existing.Id };
            return null;
        }
        else
        {
            var trade = actor.Map.Town.Trades.GetTradeById(existing.PaymentId);

            if (trade.IsComplete)
                return new Plan(TownServiceSpellsDefOf.PlanHealingSeek, caster) { ServiceRequest = existing.Id };

            if (!trade.IsAccepted)
                return null;

            if (actor.Hauled is Entity carried)
            {
                if (carried.Def != ItemDefOf.Coins || carried.StackSize != existing.Price)
                    return null;
                actor.Map.Town.Trades.MarkItem(trade.Id, carried);
                return new Plan(PlanDefOf.TradeOffer, caster) { ServiceRequest = existing.Id, TradeId = trade.Id };
            }
            else
            {
                var money = actor.Inventory.First(i => i.Def == ItemDefOf.Coins);
                return new Plan(PlanDefOf.RetrieveFromInventory, money) { ServiceRequest = existing.Id, AmountA = existing.Price };
            }
        }

        throw new UnreachableException();
    }
}
