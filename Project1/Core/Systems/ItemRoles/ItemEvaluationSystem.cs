using Project1.Core.Entities;
using Project1.Core.Entities.Actors;
using Project1.Framework;
using System;
using System.Collections.Generic;

#nullable enable

namespace Project1.Core.Systems.ItemRoles;

[EnsureStaticCtorCall]
public static class ItemEvaluationSystem
{
    static ItemEvaluationSystem()
    {
        Registry.WorldRegister<ItemPrefsDeltaEventNew>(OnItemPrefsDelta);
    }

    private static void OnItemPrefsDelta(ItemPrefsDeltaEventNew e)
    {
        var actor = e.World.Resolve<Actor>(e.ActorId);
        var manager = actor.AI.State.ItemPreferences;
        foreach (var (key, newItem, score) in e.Deltas)
            manager.CommitNew(key, newItem, score);
    }

    private static ItemRoleDef[] ItemRoles => field ??= [.. Def.Get<ItemRoleDef>()];

    static ItemEvalNew EvaluateNew(Actor actor, Entity item)
    {
        var results = new List<(ItemRoleKey Role, float Score)>();

        foreach (var role in ItemRoles)
        {
            //var score = role.Worker.GetInventoryScore(actor, item);
            var scores = role.Worker.GetRoleScores(actor, item);
            foreach (var (key, score) in scores)
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(score);
                ArgumentNullException.ThrowIfNull(key);
                results.Add((key, score));
            }
        }

        return new ItemEvalNew(item.RefId, [.. results]);
    }

    [Obsolete]
    static ItemEvaluation Evaluate(Actor actor, Entity item)
    {
        var results = new List<(ItemRoleDef Role, int Score)>();

        foreach (var role in ItemRoles)
        {
            var score = role.Worker.GetInventoryScore(actor, item);

            if (score > 0)
                results.Add((role, score));
        }

        return new ItemEvaluation(item.RefId, [.. results]);
    }
    
    public static ItemEvaluation GetOrEvaluate(Actor actor, Entity item)
    {
        var knowledge = actor.AI.State.Knowledge;

        if (knowledge.TryQuery(item, out var evaluation))
            return evaluation;

        return Evaluate(actor, item);
    }

    internal static ItemEvalNew GetOrEvaluateAndRegisterNew(Actor actor, Entity item)
    {
        var knowledge = actor.AI.State.Knowledge;

        if (knowledge.TryQueryNew(item, out var evaluation))
            return evaluation;

        evaluation = EvaluateNew(actor, item);
        knowledge.RegisterNew(item, evaluation);

        return evaluation;
    }

    [Obsolete]
    internal static ItemEvaluation GetOrEvaluateAndRegister(Actor actor, Entity item)
    {
        var knowledge = actor.AI.State.Knowledge;

        if (knowledge.TryQuery(item, out var evaluation))
            return evaluation;

        evaluation = Evaluate(actor, item);
        knowledge.Register(item, evaluation);

        return evaluation;
    }
}
