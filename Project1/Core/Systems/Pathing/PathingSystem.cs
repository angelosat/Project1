using Microsoft.Xna.Framework;
using Project1.Core.AI.Behaviors.Pathing;
using Project1.Core.Entities.Actors;
using Project1.Core.Simulation;
using Project1.Framework;

namespace Project1.Core.Systems.Pathing;

[EnsureStaticCtorCall]
internal static class PathingSystem
{
    static PathingSystem()
    {
        Registry.WorldEventHooksServer.Register<CellsInvalidatedWorldEvent>(OnCellsInvalidated);
        Registry.WorldEventHooksServer.Register<EntityTraversedCellEvent>(OnEntityTraversedCell);
    }
    private static void OnCellsInvalidated(CellsInvalidatedWorldEvent e)
    {
        var map = (StaticMap)e.Map;
        map.World.Pathing.InvalidatePaths(e.Cells);
    }
    //private static void OnCellsInvalidated(CellsInvalidatedWorldEvent e)
    //{
    //    var map = (StaticMap)e.Map;
    //    var actors = map.Entities.OfType<Actor>();
    //    var cells = e.Cells;
    //    foreach (var actor in actors)
    //    {
    //        if (actor.Path is not Path path)
    //            continue;
    //        if (cells.Any(path.Contains))
    //            actor.AI.State.Path = null;
    //    }
    //}
    private static void OnEntityTraversedCell(EntityTraversedCellEvent e)
    {
        if (e.Entity is not Actor actor)
            return;

        actor.World.Pathing.RemovePathCell(actor, e.NextCell);
    }
    //private static void OnEntityTraversedCell(EntityTraversedCellEvent e)
    //{
    //    if (e.Entity is not Actor actor)
    //        return;

    //    if (actor.Path is not Path path)
    //        return;

    //    // remove current cell from cellstotraverse
    //    // TODO confirm that it was the next expected cell?
    //    // or remove all cells until that one?
    //    if (path.CellTraversed(e.NextCell))
    //    {
    //        //$"{actor.Name} traversed {e.NextCell}".ToConsole();
    //    }
    //}

    internal static PathingToken Schedule(Actor actor, IntVec3 start, IntVec3 goal, PathEndMode finishMode)
        => actor.World.Pathing.Schedule(actor, start, goal, finishMode);

    extension(Actor actor)
    {
        internal Path Path => actor.AI.State.Path;
    }
    extension(WorldBase world)
    {
        internal WorldComp_Pathing Pathing => world.GetComp<WorldComp_Pathing>();
    }
}
