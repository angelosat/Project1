using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework.Events;

namespace Project1.Core.World.Frontiers;

public interface IWorldSpaceManager
{
    void Exit(Actor actor);

    FrontierRuntime? FrontierAt(WorldSpacePosition pos);

    FrontierRuntime Get(FrontierDef def);

    FrontierRuntime? GetFrontier(Entity entity);

    void PlaceAt(Entity entity, WorldSpacePosition pos);

    FrontierDef PlaceAtRandom(Entity entity);

    void Tick();

    ChangeNotifier Notifier { get; }
}
