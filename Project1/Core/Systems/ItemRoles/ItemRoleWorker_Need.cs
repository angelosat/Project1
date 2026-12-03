using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Needs;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Effects;
using Project1.Framework.Serialization;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Need : ItemRoleWorker<ItemRoleWorker_Need.Key>
{
    internal sealed record Key(NeedDef Need) : ItemRoleKey(ItemRoleDefOf.Need)
    {
        protected override void WriteInt(IDataWriter w)
            => w.Write(this.Need);

        internal static ItemRoleKey Create(IDataReader r)
            => new Key(r.ReadDef<NeedDef>());
    }

    NeedDef Need;
    public ItemRoleWorker_Need(NeedDef need)
    {
        this.Need = need;
    }
    public ItemRoleWorker_Need()
    {
        
    }

    public override int GetSituationalScore(Actor actor, Entity item)
    {
        if (actor.Needs.GetPercentage(this.Need) > .9f)
            return -100;
        if (!item.TryGetComponent<ConsumableComp>(out var comp))
            return -100;
        //var needRestore = comp.EffectsNew.Where(e => e.Target == needDef).Sum(e => e.Budget);
        var needRestore = comp.GetMagnitude(EffectDefOf.ModifyNeed, this.Need);
        if (needRestore <= 0)
            return -100;
        var need = actor.GetNeed(this.Need);
        var needDeficit = need.Max - need.Value;// need.Deficit;
        return (int)(needRestore * needDeficit);
    }

    public override float GetSituationalScore(Actor actor, Key key, Entity item)
    {
        if (actor.Needs.GetPercentage(key.Need) > .9f)
            return -100;
        if (!item.TryGetComponent<ConsumableComp>(out var comp))
            return -100;
        //var needRestore = comp.EffectsNew.Where(e => e.Target == needDef).Sum(e => e.Budget);
        var needRestore = comp.GetMagnitude(EffectDefOf.ModifyNeed, key.Need);
        if (needRestore <= 0)
            return -100;
        var need = actor.GetNeed(key.Need);
        var needDeficit = need.Max - need.Value;// need.Deficit;
        return (int)(needRestore * needDeficit);
    }

    public override int GetInventoryScore(Actor actor, Entity item)
    {
        if (!item.TryGetComponent<ConsumableComp>(out var comp))
            return -1;
        //var benefit = consumableComp.EffectsNew.Where(e => e.Target == needDef).Sum(e => e.Budget);
        //return (int)(benefit.HasValue ? benefit.Value * item.StackMax : 0);

        var benefit = comp.GetMagnitude(EffectDefOf.ModifyNeed, this.Need);
        return benefit * item.StackMax;
    }

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        if (!item.TryGetComponent<ConsumableComp>(out var comp))
            yield break;

        var spell = comp.Spell;
        var effects = spell.EffectsNew;

        var groups = effects
            .Where(e => e.Config is EffectConfig_ModifyNeed)
            .Select(e => (EffectConfig_ModifyNeed)e.Config)
            .GroupBy(e => e.Need, e => e.Delta);

        foreach (var group in groups)
            yield return (new Key(group.Key), group.Sum());
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.Create(r);

   
}
