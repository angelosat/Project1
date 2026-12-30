using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.AI.Behaviors.Pathing;

internal sealed class PathNode : PathNodeBase
{
    internal RegionNode RegionNodeGlobal;
    internal bool IsQueued;
    internal PathNode(MapBase map, IntVec3 global, IntVec3 goal)
    {
        this.Map = map;
        this.Global = global;
    }
    public override string ToString()
    {
        return this.Global.ToString() + " from " + (this.Parent != null ? this.Parent.Global.ToString() : "null");
    }
}
