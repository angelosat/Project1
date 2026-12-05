using Project1.Core.Entities.Actors;
using Project1.Core.Events;
using Project1.Core.Helpers;
using Project1.Core.Simulation;
using Project1.Framework;
using Project1.Framework.Events;
using Project1.Framework.Helpers;
using Project1.Framework.Serialization;

namespace Project1.Core.World.Actions;

[EnsureStaticCtorCall]
internal static class WorldActionSystem
{
    static WorldActionSystem()
    {
        Registry.WorldRegister<WorldActionBeginRequestEvent>(OnWorldActionBeginRequest);
        Registry.WorldRegister<WorldActionFinishRequestEvent>(OnWorldActionFinishRequest);
    }

    private static void OnWorldActionBeginRequest(WorldActionBeginRequestEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        e.World.Actions.Begin(actor, e.Data);
    }

    private static void OnWorldActionFinishRequest(WorldActionFinishRequestEvent e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        e.World.Actions.Finish(actor);
    }

    public static void Begin(Actor actor, WorldActionData data) =>
        actor.World.Events.Post(new WorldActionBeginRequestEvent((StaticWorld)actor.World, actor.RefId, data));

    public static void Finish(Actor actor) =>
        actor.World.Events.Post(new WorldActionFinishRequestEvent((StaticWorld)actor.World, actor.RefId));

    internal static WorldActionData CreateData(WorldActionDef def, Actor actor)
        //=> ActivatorSafe<WorldActionData>.CreateInstance(def.DataType, actor);
        => ActivatorSafe<WorldActionData>.CreateInstance(def.Worker.DataType, actor);

    internal static WorldActionData CreateData(WorldActionDef def)
        => ActivatorSafe<WorldActionData>.CreateInstance(def.Worker.DataType);
}

[NetworkReplicate]
internal record struct WorldActionBeginRequestEvent(StaticWorld World,
                                                    EntityRefId ActorId,
                                                    WorldActionData Data) 
    : IWorldEvent, ISerializableNewNew<WorldActionBeginRequestEvent>
{
    public static WorldActionBeginRequestEvent Create(IDataReader r) => 
        new()
        {
            ActorId = r.ReadEntityRefId(),
            //Data = (WorldActionData)WorldActionSystem.CreateData(r.ReadDef<WorldActionDef>()).Read(r)
            Data = WorldActionData.Create(r)
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId)
            .Write(this.Data);
}

[NetworkReplicate]
internal record struct WorldActionFinishRequestEvent(StaticWorld World,
                                                    EntityRefId ActorId) 
    : IWorldEvent, ISerializableNewNew<WorldActionFinishRequestEvent>
{
    public static WorldActionFinishRequestEvent Create(IDataReader r) =>
        new()
        {
            ActorId = r.ReadEntityRefId(),
        };

    public readonly IDataWriter Write(IDataWriter w)
        => w.Write(this.ActorId);
}

internal record struct WorldActionStartedEvent(Actor Actor, WorldActionRuntime Action) : IEventPayload { }
internal record struct WorldActionFinishedEvent(Actor Actor) : IEventPayload { }


