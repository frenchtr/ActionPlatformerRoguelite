using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Events
{
    /// <summary>
    /// Events owner. Starts an Event Encounter. Events starts Dialogs.
    /// Grants go through Rewards. The NPC does not hold RewardService.
    /// </summary>
    public interface IEvents
    {
        bool TryStart(
            IRoomIdentity room,
            ConversationAsset conversation,
            ConversationAsset emptyConversation,
            CompositeOfferingPool pool,
            BoonSwapService swapService,
            System.Action onFinished);
    }
}
