using Project1.Core.Blocks;
using Project1.Framework;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project1.Core.Systems.Construction;

[EnsureStaticCtorCall]
internal static class ConstructionSystem
{
    static ConstructionSystem()
    {
            
    }

    internal static void Complete(BlockConstructionComp comp)
    {
        var map = comp.Map;
        map.Events.Post(new ConstructionFinishedEvent(map, comp));
    }
}
