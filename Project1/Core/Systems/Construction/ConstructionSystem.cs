using Project1.Core.Blocks;
using Project1.Core.Blocks.Construction;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Input.Building;
using Project1.Core.Loot;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
using System;
using System.Linq;
using System.Numerics;

namespace Project1.Core.Systems.Construction;

[EnsureStaticCtorCall]
internal static class ConstructionSystem
{
    static ConstructionSystem()
    {
        Registry.Register<ContructionCompletingEvent>(OnConstructionCompleting);
        Registry.Register<ContructionCompletingPlayerEvent>(OnConstructionCompletingPlayer);
        Registry.Register<BulkDesignationEvent>(OnBulkDesignation);
        Registry.Register<AddWorkEvent>(OnAddWork);
    }

    private static void OnAddWork(AddWorkEvent e)
    {
        var map = e.World.Get(e.MapId);
        var comp = map.GetBlockComp<BlockConstructionComp>(e.EntityGlobal);
        comp.Advance(e.Work);
        if (comp.IsFinished)
            Complete(comp);
    }

    internal static void AddWork(BlockConstructionComp comp, int workAmount)
        => comp.Map.World.Events.Post(new AddWorkEvent((StaticWorld)comp.Map.World, comp.Map.ID, comp.Global, workAmount));

    internal static void Cancel(BlockConstructionComp comp)
        => comp.Map.World.Events.Post(new ContructionCompletingEvent((StaticWorld)comp.Map.World,
                                                                     comp.Map.ID,
                                                                     comp.Global,
                                                                     ConstructionResult.Cancel));
    internal static void Complete(BlockConstructionComp comp)
        => comp.Map.World.Events.Post(new ContructionCompletingEvent((StaticWorld)comp.Map.World,
                                                                     comp.Map.ID,
                                                                     comp.Global,
                                                                     ConstructionResult.Complete));
    internal static void Designate(MapBase map, BuildToolDef toolDef, IntVec3 begin, IntVec3 end, ConstructionDesignationArgs constructionArgs)
        => map.World.Events.Post(new BulkDesignationEvent((StaticWorld)map.World, map.ID, toolDef, begin, end, constructionArgs));
    internal static void PlayerCancel(BlockConstructionComp comp)
        => comp.Map.World.Events.Post(new ContructionCompletingPlayerEvent((StaticWorld)comp.Map.World,
                                                                     comp.Map.ID,
                                                                     comp.Global,
                                                                     ConstructionResult.Cancel));

    private static void OnBulkDesignation(BulkDesignationEvent e)
        => OnBulkDesignation(e.World.Get(e.MapId), e.Tool, e.Begin, e.End, e.Args);
    private static void OnBulkDesignation(MapBase map, BuildToolDef tool, IntVec3 begin, IntVec3 end, ConstructionDesignationArgs args)
    {
        //var positions = IntVec3Helper.GetBoxArray(begin, end);
        var positions = tool.Worker.GetPositions(begin, end);
        var removing = args.BlockDef == null;
        if (removing)
        {
            var comps = positions
                .Select(cell => map.GetBlockCompOrDefault<BlockConstructionComp>(cell))
                .Where(c => c is not null)
                .Distinct();
            foreach (var comp in comps)
                OnConstructionCompleting(comp, ConstructionResult.Cancel);
            return;
        }

        foreach (var pos in positions)
        {
            if (!map.IsValidBuildSpot(pos))
                continue;
            PlaceDesignation(map, pos, args);
        }
    }
    private static void OnConstructionCompleting(ContructionCompletingEvent e)
        => OnConstructionCompleting(e.World.Get(e.MapId), e.EntityGlobal, e.Result);
    private static void OnConstructionCompleting(MapBase map, IntVec3 cell, ConstructionResult result)
        => OnConstructionCompleting(map.GetBlockEntity(cell).GetComp<BlockConstructionComp>(), result);
    private static void OnConstructionCompleting(BlockConstructionComp comp, ConstructionResult result)
    {
        var map = comp.Map;
        var constructions = map.Town.ConstructionsManager;
        constructions.Unregister(comp);

        MapEditSystem.RemoveBlockEntity(map, comp.Global);

        if (result == ConstructionResult.Cancel)
        {
            RefundMaterials(map, comp);
            return;
        }

        var origin = comp.Parent.Cell;
        var args = comp.Args;

        MapEditSystem.Paint(MapEditContext.Simulation, map, [origin], args.BlockDef, args.Material, 0, 0, args.Orientation);
        if (map.GetBlockEntity(origin) is not BlockEntity newBuilding) // why wouldnt it be??
        {
            throw new InvalidOperationException(
                $"Completing construction of '{args.BlockDef}' at {origin}, " +
                $"but no block entity was created.");
        }
        newBuilding.GetComp<BlockBuildingComp>().SetIngredient(args.Refinement, args.Amount);
    }
    private static void OnConstructionCompletingPlayer(ContructionCompletingPlayerEvent e)
        => OnConstructionCompleting(e.World.Get(e.MapId), e.EntityGlobal, e.Result);
    static void PlaceDesignation(MapBase map, IntVec3 global, ConstructionDesignationArgs args)
    {
        // TODO check if footprint fits
        var entity = BlockDefOf.Designation.CreateEntity(global);
        var comp = entity.GetComp<BlockConstructionComp>();
        var footprint = args.BlockDef!.Block.GetFootprint(map, global, args.Orientation);
        foreach (var cell in footprint)
            entity.CellsOccupied.Add(cell.global);
        comp.SetArgs(args);

        map.Town.ConstructionsManager.Register(comp);

        var mapedit = new MapEdit(map, MapEditContext.Player);
        mapedit.AddEntity(entity);
        mapedit.Flush();
    }
    private static void RefundMaterials(MapBase map, BlockConstructionComp comp)
    {
        var items = comp.DepositedMaterials.Select(a => MaterialSystem.Create(a.refinement, a.material, a.amount));
        LootSystem.PopLoot(items, map, comp.Global, Vector3.Zero);
    }

    enum ConstructionResult { Complete, Cancel };

    [NetworkReplicate(NetworkReplicationMode.Immediate)]
    record struct ContructionCompletingPlayerEvent(StaticWorld World, MapId MapId, IntVec3 EntityGlobal, ConstructionResult Result)
        : IWorldEvent, IAuthoritative, ISerializableNewNew<ContructionCompletingPlayerEvent>
    {
        public static ContructionCompletingPlayerEvent Create(IDataReader r)
            => new()
            {
                MapId = r.ReadMapId(),
                EntityGlobal = r.ReadIntVec3(),
                Result = (ConstructionResult)r.ReadInt32()
            };
        public readonly IDataWriter Write(IDataWriter w)
            => w.Write(this.MapId)
                .Write(this.EntityGlobal)
                .Write((int)this.Result);
    }
    [NetworkReplicate]
    record struct AddWorkEvent(StaticWorld World, MapId MapId, IntVec3 EntityGlobal, float Work)
        : IWorldEvent, IAuthoritative, ISerializableNewNew<AddWorkEvent>
    {
        public static AddWorkEvent Create(IDataReader r)
            => new()
            {
                MapId = r.ReadMapId(),
                EntityGlobal = r.ReadIntVec3(),
                Work = r.ReadSingle()
            };

        public readonly IDataWriter Write(IDataWriter w)
            => w.Write(this.MapId)
                .Write(this.EntityGlobal)
                .Write(this.Work);
    }
    [NetworkReplicate]
    record struct ContructionCompletingEvent(StaticWorld World, MapId MapId, IntVec3 EntityGlobal, ConstructionResult Result)
        : IWorldEvent, IAuthoritative, ISerializableNewNew<ContructionCompletingEvent>
    {
        public static ContructionCompletingEvent Create(IDataReader r)
            => new()
            {
                MapId = r.ReadMapId(),
                EntityGlobal = r.ReadIntVec3(),
                Result = (ConstructionResult)r.ReadInt32()
            };
        public readonly IDataWriter Write(IDataWriter w)
            => w.Write(this.MapId)
                .Write(this.EntityGlobal)
                .Write((int)this.Result);
    }
    [NetworkReplicate(NetworkReplicationMode.Immediate)]
    record struct BulkDesignationEvent(StaticWorld World,
                                       MapId MapId,
                                       BuildToolDef Tool,
                                       IntVec3 Begin,
                                       IntVec3 End,
                                       ConstructionDesignationArgs Args)
        : IWorldEvent, IAuthoritative, ISerializableNewNew<BulkDesignationEvent>
    {
        public static BulkDesignationEvent Create(IDataReader r)
            => new()
            {
                MapId = r.ReadMapId(),
                Tool = r.ReadDef<BuildToolDef>(),
                Begin = r.ReadIntVec3(),
                End = r.ReadIntVec3(),
                //Removing = r.ReadBoolean(),
                Args = ConstructionDesignationArgs.Create(r),
            };
        public readonly IDataWriter Write(IDataWriter w)
        //=> w.Write(this.MapId)
        //    .Write(this.Begin)
        //    .Write(this.End)
        //    .Write(this.Args);
        {
            w
                .Write(this.MapId)
                .Write(this.Tool)
                .Write(this.Begin)
                .Write(this.End);
            //.Write(this.Removing);
            this.Args.Write(w);
            return w;
        }
    }
}
