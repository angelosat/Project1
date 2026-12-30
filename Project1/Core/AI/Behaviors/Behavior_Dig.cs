using Project1.Core.Entities.Actors;
using Project1.Core.Systems.Physics;
using Project1.Framework;
using System.Collections.Generic;

namespace Project1.Core.AI.Behaviors;

sealed class Behavior_Dig : Behavior_Default
{
    public override string Name { get; } = "Digging";
    protected override IEnumerable<string> ErrorsInt()
    {
        var actor = this.Actor;
        var target = this.Plan.TargetA;
        var cell = target.Global.ToCell();
        var map = actor.Map!;
        var entitiesOnCell = map.GetEntitiesAt(cell);
        List<string> actorsOnCell = [];
        foreach(var entity in entitiesOnCell)
        {
            if (entity == actor)
                continue;
            if (entity is not Actor otherActor)
                continue;
            if (!otherActor.AtRest)
                continue;
            actorsOnCell.Add(otherActor.Name);
        }
        if (actorsOnCell.Count > 0)
            yield return $"{cell} is supporting: {string.Join(", ", actorsOnCell)}";
    }
}
