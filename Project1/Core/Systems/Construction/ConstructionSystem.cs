using Project1.Core.Blocks;
using Project1.Core.Blocks.Construction;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Loot;
using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Serialization;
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
    }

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
    internal static void Designate(MapBase map, IntVec3 begin, IntVec3 end, ConstructionDesignationArgs constructionArgs, bool removing)
        => map.World.Events.Post(new BulkDesignationEvent((StaticWorld)map.World, map.ID, begin, end, constructionArgs, removing));
    internal static void PlayerCancel(BlockConstructionComp comp)
        => comp.Map.World.Events.Post(new ContructionCompletingPlayerEvent((StaticWorld)comp.Map.World,
                                                                     comp.Map.ID,
                                                                     comp.Global,
                                                                     ConstructionResult.Cancel));

    private static void OnBulkDesignation(BulkDesignationEvent e)
        => OnBulkDesignation(e.World.Get(e.MapId), e.Begin, e.End, e.Args, e.Removing);
    private static void OnBulkDesignation(MapBase map, IntVec3 begin, IntVec3 end, ConstructionDesignationArgs args, bool removing)
    {
        var positions = IntVec3Helper.GetBoxArray(begin, end);

        if (removing)
        {
            //RemoveDesignation(map, positions);
            foreach (var pos in positions)
                OnConstructionCompleting(map, pos, ConstructionResult.Cancel);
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
    {
        var entity = map.GetBlockEntity(cell);
        var comp = entity.GetComp<BlockConstructionComp>();

        var constructions = map.Town.ConstructionsManager;
        constructions.Unregister(comp);

        //foreach (var child in entity.CellsOccupied)
        //    map.GetChunk(child).InvalidateSlice(child.Z);

        MapEditSystem.RemoveBlockEntity(map, cell);

        if (result == ConstructionResult.Cancel)
        {
            RefundMaterials(map, entity, comp);
            return;
        }

        var origin = comp.Parent.OriginGlobal;
        var args = comp.Args;

        MapEditSystem.Paint(MapEditContext.Simulation, map, [origin], args.BlockDef, args.Material, 0, 0, args.Orientation);
        if (map.GetBlockEntity(origin) is not BlockEntity newBuilding) // why wouldnt it be??
            throw new System.Exception();
        newBuilding.GetComp<BlockBuildingComp>().SetIngredient(args.Refinement, args.Amount);
    }
    private static void OnConstructionCompletingPlayer(ContructionCompletingPlayerEvent e)
        => OnConstructionCompleting(e.World.Get(e.MapId), e.EntityGlobal, e.Result);
    static void PlaceDesignation(MapBase map, IntVec3 global, ConstructionDesignationArgs args)
    {
        var entity = BlockDefOf.Designation.CreateEntity(global);
        var comp = entity.GetComp<BlockConstructionComp>();
        var footprint = args.BlockDef.Block.GetFootprint(map, global, args.Orientation);
        foreach (var cell in footprint)
            entity.CellsOccupied.Add(cell.global);
        comp.SetArgs(args);

        map.Town.ConstructionsManager.Register(comp);

        //MapEditSystem.Paint(MapEditContext.Player, map, entity.CellsOccupied, BlockDefOf.Designation, args.Material, args.data)
        var mapedit = new MapEdit(map, MapEditContext.Player);
        mapedit.AddEntity(entity);
        mapedit.Flush();
    }
    private static void RefundMaterials(MapBase map, BlockEntity entity, BlockConstructionComp comp)
    {
        var items = comp.DepositedMaterials.Select(a => MaterialSystem.Create(a.refinement, a.material, a.amount));
        LootSystem.PopLoot(items, map, entity.OriginGlobal, Vector3.Zero);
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
                                       IntVec3 Begin,
                                       IntVec3 End,
                                       ConstructionDesignationArgs Args,
                                       bool Removing)
        : IWorldEvent, IAuthoritative, ISerializableNewNew<BulkDesignationEvent>
    {
        public static BulkDesignationEvent Create(IDataReader r)
            => new()
            {
                MapId = r.ReadMapId(),
                Begin = r.ReadIntVec3(),
                End = r.ReadIntVec3(),
                Removing = r.ReadBoolean(),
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
                .Write(this.Begin)
                .Write(this.End)
                .Write(this.Removing);
            this.Args.Write(w);
            return w;
        }
    }
}
