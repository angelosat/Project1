using Project1.Framework.Helpers;
using Project1.Framework.Serialization;
using System.Collections.Generic;

namespace Project1.Core.Systems.Encounters;

internal class EncounterDamageTracker(EntityRefId actorId) : IKeyable<EntityRefId>
{
    readonly EntityRefId ActorId = actorId;

    readonly Dictionary<EntityRefId, float> TotalIncomingDamage = [];

    public EntityRefId GetKey() => this.ActorId;

    internal void Add(EntityRefId source, float damage)
        => this.TotalIncomingDamage.AddOrUpdate(source, damage, e => e + damage);
}
