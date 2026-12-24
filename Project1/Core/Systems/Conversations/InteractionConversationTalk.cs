using Project1.Core.Interactions;

namespace Project1.Core.Systems.Conversations;
internal class InteractionConversationTalk : InteractionWorker<InteractionContext_Conversation>
{
    static InteractionContext_Conversation TypedContext(Interaction i) => (InteractionContext_Conversation)i.Context;

    internal override bool HasFailed(Interaction i)
        => !TypedContext(i).Conversation.IsRunning;

    internal override void OnFinish(Interaction i)
    {
        if (i.Actor.Net.IsClient)
            return;
        i.Actor.Map!.Town.Conversations.Advance(i.Actor);
    }
}
