using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Framework;
using System;
using System.Linq;

namespace Project1.Core.Systems.Pathing;

[EnsureStaticCtorCall]
internal static class PathingSystem
{
    static PathingSystem()
    {
        Registry.WorldEventHooksServer.Register<CellsInvalidatedWorldEvent>(OnCellsInvalidated);
        Registry.WorldEventHooksServer.Register<EntityTraversedCellEvent>(OnEntityTraversedCell);
    }

    private static void OnEntityTraversedCell(EntityTraversedCellEvent e)
    {
        if (e.Entity is not Actor actor)
            return;


        if (actor.Path is not Path path)
            return;

        // remove current cell from cellstotraverse
        // TODO confirm that it was the next expected cell?
        // or remove all cells until that one?
        if (path.CellTraversed(e.NextCell))
        {
            //$"{actor.Name} traversed {e.NextCell}".ToConsole();
        }
    }

    private static void OnCellsInvalidated(CellsInvalidatedWorldEvent e)
    {
        var map = e.Map;
        var world = map.World;
        var actors = world.GetEntities<Actor>();
        var cells = e.Cells;
        foreach(var actor in actors)
        {
            if (actor.Path is not Path path)
                continue;
            if (cells.Any(path.Contains))
                actor.AI.State.Path = null;
        }
    }
    extension(Actor actor)
    {
        internal Path Path => actor.AI.State.Path;
    }
}
