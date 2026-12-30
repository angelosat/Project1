using Project1.Core.Simulation;
using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors.Pathing;

internal abstract class PathNodeBase
{
    internal MapBase Map;
    internal IntVec3 Global;
    internal PathNodeBase Parent;
    internal float CostToGoal;
    internal float CostFromStart;
    internal List<IntVec3> CellsToTraverse = [];
}
