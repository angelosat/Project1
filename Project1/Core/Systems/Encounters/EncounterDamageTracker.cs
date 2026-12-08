using Project1.Core.Simulation;
using Project1.Framework.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Systems.Encounters;

internal class EncounterDamageTracker(EntityRefId actorId) : IKeyable<EntityRefId>
{
    readonly EntityRefId ActorId = actorId;

    readonly Dictionary<EntityRefId, DamageRecord> RecordsBySource = [];

    internal void Add(SimulationTick now, EntityRefId source, float damage)
    {
        if (!this.RecordsBySource.TryGetValue(source, out var record))
            record = new DamageRecord { Source = source, Start = now };
        record.MaxHit = Math.Max(record.MaxHit, damage);
        record.LastHit = damage;
        record.TotalDamage += damage;
        this.RecordsBySource[source] = record;
    }

    internal EntityRefId GetMaxBy(Func<DamageRecord, float> selector)
        => this.RecordsBySource.Values.MaxBy(selector).Source;

    #region IKeyable implementations
    public EntityRefId Key => this.ActorId;
    #endregion
}
