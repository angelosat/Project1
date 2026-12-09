using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems.Attributes;
using Project1.Core.Systems.Biology;
using Project1.Core.Systems.Stats;
using Project1.Core.World.Actions;
using Project1.Core.World.Frontiers;
using Project1.Framework.Serialization;
using System;
using System.Linq;

namespace Project1.Core.World.Combat;

internal sealed record WorldActionData_Attack : WorldActionData, IEntityTargetedWorldActionData
{

    public required EntityRefId TargetId { get; internal set; }

    protected override void ReadInt(IDataReader r)
    {
        this.TargetId = r.ReadEntityRefId();
    }

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(this.TargetId);
    }

    internal override WorldActionDef Def => WorldActionDefOf.Attack;
}

internal sealed class WorldActionWorker_Attack : WorldActionWorker
{

    static WorldActionData_Attack Typed(WorldActionData data) => (WorldActionData_Attack)data;

    internal override float GetDurationMultiplier(Actor actor, WorldActionData data)
        => actor[StatDefOf.SwingSpeed];

    internal override string GetStatusText(WorldActionRuntime runtime) =>
        $"{base.GetStatusText(runtime)}: {runtime.World.Resolve(Typed(runtime.Data).TargetId).Name}";

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        var typed = (WorldActionData_Attack)data;

        // if this is the first attack on an ambushed opponent, this means that there is not compat runtime yet
        // so interuprt the target actor's worldaction if any, and create a combat runtime
        var world = (StaticWorld)actor.World;
        var target = world.Resolve<Actor>(typed.TargetId);
        var frontiers = (FrontierManager)world.Space;

        // check if the target is still in the relevant overworld context and cancel the combat if not
        // NO this action is not responsible for cancelling combat
        //if (actor.Frontier != target.Frontier)
        //{
        //    world.Combat.Cancel(actor);
        //    return;
        //}

        //if (frontiers.GetPoi(actor) != frontiers.GetPoi(target))
        //{
        //    world.Combat.Cancel(actor);
        //    return;
        //}

        CombatSystem.PerformMeleeAttack(actor, target);
        //if (target.IsIncapacitated)
        //{
        //    var invItems = target.Inventory.GetItems();
        //    var gear = target.Gear.GetItems();
        //    var loot = invItems.Union(gear).Select(i => i.RefId).ToArray();
        //    WorldActionWorker_Loot.Begin(actor, loot);
        //}
    }

    internal override Type DataType => typeof(WorldActionData_Attack);
    //{
    //    var dexterity = actor.Attributes.Get(AttributeDefOf.Dexterity);
    //    var dexMultiplier = 1 - dexterity / 100f;
    //    var speed = actor[StatDefOf.SwingSpeed];
    //    return speed * dexMultiplier;
    //}
}
