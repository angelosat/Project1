using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Systems.Consumables;
using Project1.Core.Systems.Effects;
using Project1.Core.Systems.Magic;
using Project1.Core.Systems.Resources;
using Project1.Framework.Serialization;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.ItemRoles;

sealed class ItemRoleWorker_Fortify : ItemRoleWorker<ItemRoleWorker_Fortify.Key>
{
    internal sealed record Key(ResourceDef Resource) : ItemRoleKey(ItemRoleDefOf.Fortify)
    {
        protected override void WriteInt(IDataWriter w)
            => w.Write(this.Resource);

        internal static ItemRoleKey CreateInt(IDataReader r)
            => new Key(r.ReadDef<ResourceDef>());
    }

    protected override float GetSituationalScore(Actor actor, Key key, Entity item)
    {
        if (actor.Effects.Any<EffectData_ResourceFortify>(d => d.Resource == key.Resource))
            return 0;
        var comp = item.GetComponent<ConsumableComp>();
        var magnitude = comp.GetMagnitude(EffectDefOf.ResourceFortify, key.Resource);
        return magnitude;
    }

    internal override IEnumerable<(ItemRoleKey key, float score)> GetRoleScores(Actor actor, Entity item)
    {
        //if (!item.TryGetComponent<ConsumableComp>(out var comp))
        //    yield break;
        //var magnitude = comp.GetMagnitude(EffectDefOf.ResourceFortify, resource);
        //yield return (new Key(), magnitude);
        if (!item.TryGetComponent<ConsumableComp>(out var comp))
            yield break;

        var spell = comp.Spell;
        var effects = spell.EffectsNew;

        var groups = effects
            .Where(e => e.Config is EffectConfig_ResourceFortify)
            .Select(e => (EffectConfig_ResourceFortify)e.Config)
            .GroupBy(e => e.Resource, e => e.Delta);

        foreach (var group in groups)
            yield return (new Key(group.Key), group.Sum());
    }

    internal override ItemRoleKey CreateKey(IDataReader r)
        => Key.CreateInt(r);
}
