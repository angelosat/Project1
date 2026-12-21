using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Simulation;
using Project1.Core.Systems.Entities;
using Project1.Framework;
using System;
using System.Collections.Generic;

namespace Project1.Core.Loot;

[EnsureStaticCtorCall]
public static class LootSystem
{
    internal static void PopLoot(IEnumerable<Entity> items, MapBase map, Vector3 global, Vector3 initialVelocity)
    {
        if (map.Net.IsClient)
            return;
        var r = map.World.Random;
        foreach (var item in items)
        {
            EntitySystem.Register(item, map.World);
            EntitySystem.Spawn(item, map, global, initialVelocity + RandomPopVelocity(r));
        }
    }

    static Vector3 RandomPopVelocity(Random random)
    {
        double angle = random.NextDouble() * (Math.PI + Math.PI);
        double w = Math.PI / 4f;

        float verticalForce = .3f;
        float horizontalForce = .1f;
        float x = horizontalForce * (float)(Math.Sin(w) * Math.Cos(angle));
        float y = horizontalForce * (float)(Math.Sin(w) * Math.Sin(angle));
        float z = verticalForce * (float)Math.Cos(w);

        var direction = new Vector3(x, y, z);
        return direction;
    }
}

//internal class LootSystemOld : SimulationSystem
//{
//    public LootSystemOld(MapBase map) : base(map)
//    {
//        map.Events.ListenTo<LootDropEvent>(OnLootDropNew);
//    }

//    private void OnLootDropNew(LootDropEvent e)
//    {
//        var map = e.Map;
//        if (map.Net.IsClient)
//            return;
//        var rng = Server.Instance.GetRandom();
//        var global = e.Global;
//        var vel = e.Velocity;
//        foreach (var entity in e.Entities)
//        {
//            //map.World.Register(entity);
//            EntitySystem.Register(entity, map.World);
//            var velocity = vel + RandomPopVelocity(rng);
//            EntitySystem.Spawn(entity, map, global, velocity);
//        }
//    }

//    static public Vector3 RandomPopVelocity(RandomThreaded random)
//    {
//        double angle = random.NextDouble() * (Math.PI + Math.PI);
//        double w = Math.PI / 4f;

//        float verticalForce = .3f;
//        float horizontalForce = .1f;
//        float x = horizontalForce * (float)(Math.Sin(w) * Math.Cos(angle));
//        float y = horizontalForce * (float)(Math.Sin(w) * Math.Sin(angle));
//        float z = verticalForce * (float)Math.Cos(w);

//        var direction = new Vector3(x, y, z);
//        return direction;
//    }
//}