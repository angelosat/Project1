using Project1.Core.Entities.Actors;
using Project1.Core.Interactions;
using System.Collections.Generic;

namespace Project1.Core.Systems.Interactions;

public sealed class InteractionCondition(
    InteractionDef def,
    Actor actor,
    InteractionTarget target,
    int count = 0)
{
    public InteractionDef Def { get; } = def;
    public InteractionContext Context { get; } = def.CreateContext(actor, target, count);

    public IEnumerable<string> Errors()
        => this.Def.Worker.Errors(this.Context);
}
