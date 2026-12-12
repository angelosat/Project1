using Project1.Core.Entities.Actors;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Core.Systems;
using Project1.Core.Systems.Encounters;
using Project1.Core.Systems.Inventory;
using Project1.Core.Systems.Materials;
using Project1.Core.Systems.Skills;
using Project1.Core.Systems.Stats;
using Project1.Core.World.Frontiers;
using Project1.Framework.Serialization;
using System;

namespace Project1.Core.World.Actions;

internal sealed record WorldActionData_HarvestResource : WorldActionData
{
    internal override WorldActionDef Def => WorldActionDefOf.HarvestResource;

    internal required MaterialRefinementDef Refinement;

    internal required MaterialDef Material;

    protected override void WriteInt(IDataWriter w)
    {
        w.Write(this.Refinement);
        w.Write(this.Material);
    }

    protected override void ReadInt(IDataReader r)
    {
        this.Refinement = r.ReadDef<MaterialRefinementDef>();
        this.Material = r.ReadDef<MaterialDef>();
    }
}

internal sealed class WorldActionWorker_HarvestResource : WorldActionWorker
{
    internal override Type DataType => typeof(WorldActionData_HarvestResource);

    static WorldActionData_HarvestResource Typed(WorldActionData data) => (WorldActionData_HarvestResource)data;

    internal override void Resolve(Actor actor, WorldActionData data)
    {
        if (!EncounterSystem.TryHarvestResource(actor))
            return;

        var typed = Typed(data);
        var frontier = actor.Frontier;
        var tier = frontier.Def.Tier;
        var selectedRef = typed.Refinement;
        //var selectedMat = MaterialSystem.ByTierAndType(tier, selectedRef);
        var selectedMat = typed.Material;
        var skill = selectedMat.Type.GatheringSkill;
        var item = MaterialSystem.Create(selectedRef, selectedMat, 1);
        InventorySystem.Give(actor, item, out var stack);
        actor.World.Events.Post(new ActorLootedItemEvent((StaticWorld)actor.World, actor.RefId, stack.RefId));
        SkillsSystem.SkillUp(actor, skill, 10);
    }

    internal override string GetStatusText(WorldActionRuntime runtime)
    {
        var typed = Typed(runtime.Data);
        return $"Harvesting {typed.Material.LabelReadable} {typed.Refinement.LabelReadable}";
    }

    internal override float GetDurationMultiplier(Actor actor, WorldActionData data)
    {
        var typed = Typed(data);
        var material = typed.Material;
        var stat = 1f - actor[StatDefOf.HarvestSpeed, material.Type.GatheringSkill];
        return stat;
    }
}
