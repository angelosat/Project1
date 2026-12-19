using Project1.Core.Simulation;
using Project1.Core.Systems.Materials;
using Project1.Framework;

namespace Project1.Core.Towns.Zones
{
    class ZoneGrowingWorker : ZoneWorker
    {
        public override bool IsValidLocation(MapBase map, IntVec3 global)
        {
            if (!map.IsSolid(global))
                return false;
            if (map.IsSolid(global.Above))
                return false;
            //var cell = map.GetCell(global);
            var mat = map.GetMaterial(global, out _, out _);
            if (mat != MaterialDefOf.Soil)
                return false;
            return true;
        }
    }
}
