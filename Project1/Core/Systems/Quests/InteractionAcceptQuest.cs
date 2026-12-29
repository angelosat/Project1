using Project1.Core.Interactions;
using Project1.Core.Systems.Inventory;

namespace Project1.Core.Systems.Quests;

sealed class Interaction_CompleteQuest : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.FirstContact;
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient)
            return;
        var map = actor.Map;
        var manager = map.Town.QuestManagerNew;
        InteractionHelpers.TryDepositCarriedItemInsideBlockOrSpawn(actor, i.Target.Global);
        var reward = manager.CompleteNextQuest(actor, i.Target.Global);
        actor.Inventory.HaulNew(reward, reward.StackSize);
    }
}
sealed class InteractionAcceptQuest : InteractionWorker
{
    internal override IInteractionController Controller => InteractionControllers.Timed;
    internal override void OnSuccess(Interaction i)
    {
        var actor = i.Actor;
        if (actor.Net.IsClient)
            return;
        var map = actor.Map;
        var manager = map.Town.QuestManagerNew;
        manager.TryAcceptAllQuests(i.Target.Global, actor);
    }
}
