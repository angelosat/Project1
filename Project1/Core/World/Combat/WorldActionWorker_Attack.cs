using Project1.Core.Attributes;
using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Stats;
using Project1.Core.Systems.Biology;
using Project1.Core.World.Actions;
using Project1.Core.World.Frontiers;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.World.Combat;

internal sealed record WorldActionData_Attack : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.Attack;

    internal required EntityRefId TargetId;

    //internal Actor Target => field ??= this.Actor.World.Resolve<Actor>(this.TargetId);

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(this.TargetId);
    }

    protected override void ReadInt(IDataReader r)
    {
        this.TargetId = r.ReadEntityRefId();
    }
}

internal sealed class WorldActionWorker_Attack : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_Attack);

    //public static (WorldActionDef, WorldActionData) Create(Actor actor, EntityRefId targetId)
    //    => (WorldActionDefOf.Attack, new WorldActionData_Attack(actor) { TargetId =  targetId });

    static WorldActionData_Attack Typed(WorldActionData data) => (WorldActionData_Attack)data;

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_Attack)data;

        // if this is the first attack on an ambushed opponent, this means that there is not compat runtime yet
        // so interuprt the target actor's worldaction if any, and create a combat runtime
        var world = (StaticWorld)actor.World;
        var target = world.Resolve<Actor>(typed.TargetId);
        var frontiers = (FrontierManager)world.Space;

        // check if the target is still in the relevant overworld context and cancel the combat if not
        if (actor.Frontier != target.Frontier)
        {
            world.Combat.Cancel(actor);
            return;
        }

        if (frontiers.GetPoi(actor) != frontiers.GetPoi(target))
        {
            world.Combat.Cancel(actor);
            return;
        }

        CombatSystem.PerformMeleeAttack(actor, target);
        if (target.IsIncapacitated)
        {
            var invItems = target.Inventory.GetItems();
            var gear = target.Gear.GetItems();
            var loot = invItems.Union(gear).Select(i => (EntityRefId)i.RefId).ToArray();
            WorldActionWorker_Loot.Begin(actor, loot);
        }
    }

    internal override string GetStatusText(WorldActionRuntime runtime)
    {
        //return $"{base.GetStatusText(runtime)}: {Typed(runtime.Data).Target.Name}";
        return $"{base.GetStatusText(runtime)}: {runtime.World.Resolve(Typed(runtime.Data).TargetId).Name}";
    }

    internal override float GetDurationMultiplier(Actor actor, WorldActionData data)
    {
        var dexterity = actor.Attributes.Get(AttributeDefOf.Dexterity);
        var dexMultiplier = 1 - dexterity / 100f;
        var speed = actor.Stats.GetResolved(StatDefOf.SwingSpeed);
        return speed * dexMultiplier;
    }
}

