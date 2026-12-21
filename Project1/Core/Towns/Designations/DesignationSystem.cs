using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Entities;
using Project1.Framework;
using System;
using System.Linq;

namespace Project1.Core.Towns.Designations;

[EnsureStaticCtorCall]
public static class DesignationSystem
{
    static DesignationSystem()
    {
        Registry.Register<EntityDespawnedNewEvent>(OnEntityDespawned);
    }

    private static void OnEntityDespawned(EntityDespawnedNewEvent e)
    {
        var entity = e.Entity;
        var manager = entity.Map.Town.DesignationManager;
        manager.RemoveEntities([entity]);
    }
}
