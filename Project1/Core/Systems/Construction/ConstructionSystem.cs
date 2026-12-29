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
    internal static void PlayerCancel(BlockConstructionComp comp)
        => comp.Map.World.Events.Post(new ContructionCompletingPlayerEvent((StaticWorld)comp.Map.World,
                                                                     comp.Map.ID,
                                                                     comp.Global,
                                                                     ConstructionResult.Cancel));

    private static void OnConstructionCompleting(ContructionCompletingEvent e)
        => OnConstructionCompleting(e.World.Get(e.MapId), e.EntityGlobal, e.Result);
    private static void OnConstructionCompleting(MapBase map, IntVec3 cell, ConstructionResult result)
    {
        var entity = map.GetBlockEntity(cell);
        var comp = entity.GetComp<BlockConstructionComp>();
        var constructions = map.Town.ConstructionsManager;

        constructions.DesignationEntities.Remove(comp);
        foreach (var child in entity.CellsOccupied)
        {
            constructions.DesignationLocations.Remove(child);
            map.GetChunk(child).InvalidateSlice(child.Z);
        }

        MapEditSystem.RemoveBlockEntity(map, cell);

        if (result == ConstructionResult.Cancel)
        {
            RefundMaterials(map, entity, comp);
            return;
        }

        var origin = comp.Parent.OriginGlobal;
        var args = comp.Args;

        MapEditSystem.Paint(MapEditContext.Simulation, map, [origin], args.BlockDef, args.Material, 0, 0, args.Orientation);
        if (map.GetBlockEntity(origin) is BlockEntity newBuilding)
            newBuilding.GetComp<BlockBuildingComp>().SetIngredient(args.Refinement, args.Amount);
    }
    private static void OnConstructionCompletingPlayer(ContructionCompletingPlayerEvent e)
        => OnConstructionCompleting(e.World.Get(e.MapId), e.EntityGlobal, e.Result);
    private static void RefundMaterials(MapBase map, BlockEntity entity, BlockConstructionComp comp)
    {
        var items = comp.DepositedMaterials.Select(a => MaterialSystem.Create(a.refinement, a.material, a.amount));
        LootSystem.PopLoot(items, map, entity.OriginGlobal.Above, Vector3.Zero);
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
}
