using Project1.Core.Entities;
using Project1.Core.Entities.Actors;

namespace Project1.Core.World.Frontiers;

public interface IWorldSpaceManager
{
    void Exit(Actor actor);
    FrontierDef PlaceAtRandom(Entity entity);
    void PlaceAt(Entity entity, WorldSpacePosition pos);
    FrontierRuntime? GetFrontier(Entity entity);
    FrontierRuntime Get(FrontierDef def);
    void Tick();
    FrontierDef? FrontierAt(WorldSpacePosition pos);
}
