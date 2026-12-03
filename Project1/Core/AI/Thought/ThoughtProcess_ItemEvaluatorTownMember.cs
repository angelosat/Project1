using Project1.Core.Entities;
using Project1.Core.Systems.ItemRoles;
using Project1.Core.Towns.Services.Shops;

namespace Project1.Core.AI.Thought;
internal sealed class ThoughtProcess_ItemEvaluatorTownMember : ThoughtProcess
{
    internal override void TickOffMap(AIState state)
    {
    }

    internal override void TickOnMap(AIState state)
    {
        var actor = state.Owner;
        if (!actor.IsSpawned)
            return;
        var preferences = state.ItemPreferences;
        var evaluations = state.ItemEvaluation;
        if (evaluations.Dequeue() is Entity item)
        {
            if (item.Map is null) // item has despawned since being enqueued for evaluation
                return;
            if (item.OwnerId != EntityRefId.Null)
                return;
            if (item.IsForSale)
                return;
            //var result = ItemEvaluationSystem.GetOrEvaluateAndRegister(actor, item);
            var result = ItemEvaluationSystem.GetOrEvaluateAndRegisterNew(actor, item);
            if (actor.Map.Town.IsClaimedBySystem(item))
                return;
            //preferences.TryPreCommit(item, result);
            preferences.TryPreCommitNew(item, result);
        }
    }
}
