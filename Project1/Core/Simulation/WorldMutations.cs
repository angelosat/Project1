using Microsoft.Xna.Framework;
using Project1.Core.Blocks;
using Project1.Core.Blocks.Construction;
using Project1.Core.Entities;
using Project1.Core.Loot;
using Project1.Core.Systems.Crafting;
using Project1.Core.Systems.Materials;
using Project1.Framework;
using System.Collections.Generic;
using System.Linq;

namespace Project1.Core.Simulation
{
    public static class WorldMutations
    {
        public static void BreakBlock(MapBase map, IntVec3 global)
        {
            //var cell = map.GetCell(global);
            //var block = cell.Block;
            var block = map.GetBlockDef(global);
            if (block.BreakProduct is Def breakProductProfile)
            {
                var mat = map.GetMaterial(global, out _, out _);
                var entity = EntityFactory.Create(breakProductProfile, null, mat);// cell.Material);
                map.Events.Post(new LootDropEvent([entity], map, global));
                LootSystem.PopLoot([entity], map, global, Vector3.Zero);
            }
            //MapEdit
            //    .Begin(map, MapEditContext.Simulation)
            //    .Erase([global])
            //    .Flush();
            MapEditSystem.Paint(MapEditContext.Simulation, map, [global], BlockDefOf.Air, MaterialDefOf.Air, 0, 0, 0);
        }
        public static void DeconstructBlock(MapBase map, IntVec3 global)
        {
            //var query = map.Query(global);
            //var cell = query.Cell;
            //var block = cell.Block;
            var block = map.GetBlockDef(global);
            var blockentity = map.GetBlockEntity(global);
            List<Entity> loot = [];
            //if (block.BlockDef.ConstructionProfile is ConstructionProfile constrProf)
            //{
            //    //foreach (var refinement in constrProf.Refinements)
            //    //    loot.Add(EntityFactory.Create(refinement, null, cell.Material));
            //    loot.Add(RawMaterialSystem.Create(cell.Material));
            //    map.Events.Post(new LootDropEvent([.. loot], map, global));
            //}
            if (blockentity?.GetComp<BlockBuildingComp>() is BlockBuildingComp comp)
            {
                if (comp.IngredientUsed is MaterialRefinementDef matRef)
                {
                    var mat = map.GetMaterial(global, out _, out _);
                    var refund = MaterialSystem.Create(matRef, mat);
                    map.Events.Post(new LootDropEvent([refund], map, global));
                }
            }
            else if (block.ConstructionProfile is ConstructionProfile constrProf)
            {
                //foreach (var refinement in constrProf.Refinements)
                //    loot.Add(EntityFactory.Create(refinement, null, cell.Material));
                var mat = map.GetMaterial(global, out _, out _);
                loot.Add(MaterialSystem.Create(constrProf.Refinements.Single(), mat));
                map.Events.Post(new LootDropEvent([.. loot], map, global));
            }
            //MapEdit
            //    .Begin(map, MapEditContext.Simulation)
            //    .Erase([global])
            //    .Flush();
            MapEditSystem.Paint(MapEditContext.Simulation, map, [global], BlockDefOf.Air, MaterialDefOf.Air, 0, 0, 0);

        }
    }
}
