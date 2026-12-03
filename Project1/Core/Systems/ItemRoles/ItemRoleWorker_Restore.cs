using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Resources;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Restore : ItemRoleWorker<ItemRoleWorker_Restore.Key>
{
    internal sealed record Key(ResourceDef Resource) : ItemRoleKey(ItemRoleDefOf.Restore)
    {
        protected override void WriteInt(IDataWriter w)
            => w.Write(this.Resource);

        internal static ItemRoleKey Create(IDataReader r)
            => new Key(r.ReadDef<ResourceDef>());
    }

    ResourceDef Resource;

    public ItemRoleWorker_Restore(ResourceDef resource)
    {
        this.Resource = resource;   
    }
    public ItemRoleWorker_Restore()
    {
        
    }

    public override int GetInventoryScore(Actor actor, Entity item)
    {
        if (!item.TryGetComponent<ConsumableComp>(out var comp))
            return -1;
        var magnitude = comp.GetMagnitude(EffectDefOf.ResourceDelta, this.Resource);
        return magnitude;
    }

    public override int GetSituationalScore(Actor actor, Entity item)
    {
        var comp = item.GetComponent<ConsumableComp>();
        var magnitude = comp.GetMagnitude(EffectDefOf.ResourceDelta, this.Resource);
        var deficit = actor.Resources.GetDeficit(this.Resource);
        return Math.Min(deficit, magnitude);
        //return deficit > magnitude ? deficit : -1;
    }
    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
    {
        var comp = item.GetComponent<ConsumableComp>();
        var magnitude = comp.GetMagnitude(EffectDefOf.ResourceDelta, key.Resource);
        var deficit = actor.Resources.GetDeficit(key.Resource);
        return Math.Min(deficit, magnitude);
    }
    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        if (!item.TryGetComponent<ConsumableComp>(out var comp))
            yield break;

        var spell = comp.Spell;
        var effects = spell.EffectsNew;

        var groups = effects
            .Where(e => e.Config is EffectConfig_ResourceDelta)
            .Select(e => (EffectConfig_ResourceDelta)e.Config)
            .GroupBy(e => e.Resource, e => e.Delta);

        foreach (var group in groups)
            yield return (new Key(group.Key), group.Sum());
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.Create(r);

    
}
