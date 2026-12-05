using Microsoft.Xna.Framework;
using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Stats;
using System;

namespace Project1.Core.Systems.Resources;

internal class Resource_Patience : ResourceWorker
{
    public Resource_Patience(ResourceDef resourceDef) : base(resourceDef)
    {
    }

    [Obsolete]
    internal override int GetMax(Entity owner)
        => (int)StatDefOf.MaxPatience.Worker.CalculateActorStat(null, (Actor)owner);

    public override string Description => "patience resource description";

    public override Color GetBarColor(ResourceRuntime resource) => Color.Bisque;

    public override string GetBarLabel(ResourceRuntime resource) => resource.Def.LabelReadable;
}
