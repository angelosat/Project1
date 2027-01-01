using Project1.Core.Blocks;
using Project1.Core.Entities;
using System;
using System.Collections.Generic;

namespace Project1.Core.Simulation
{
    public abstract class MapComponent(MapBase map)
    {
        internal MapBase Map { get; } = map;

        public virtual void Tick() { }
        protected virtual internal void ResolveReferences() { }
        internal virtual IEnumerable<(string Label, Action Action)> GetResolveReferenceTasks()
        {
            yield return ($"Initializing Map", this.ResolveReferences);
        }
        internal virtual void Scan(BlockEntity be) { }

        internal virtual void Scan(Entity entity) { }
    }
}