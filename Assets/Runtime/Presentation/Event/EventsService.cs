using System;
using TravisRFrench.ActionPlatformerRoguelite.Application.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Application.Event;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Event;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Event
{
    /// <summary>
    /// Starts an Event: binds the room pool on Rewards, then Dialogs plays the conversation.
    /// Dialog invokes go to Rewards or Trade. The NPC does not hold RewardService.
    /// </summary>
    public sealed class EventsService : IEvents
    {
        private readonly IRewards rewards;
        private readonly IDialogs dialogs;
        private readonly UIService uiService;

        public EventsService(IRewards rewards, UIService uiService, IDialogs dialogs = null)
        {
            this.rewards = rewards ?? RewardsAccess.Current;
            this.uiService = uiService;
            this.dialogs = dialogs ?? new DialogsPlayer();
        }

        public IDialogs Dialogs => this.dialogs;

        public bool TryStart(
            IRoomIdentity room,
            ConversationAsset conversation,
            ConversationAsset emptyConversation,
            CompositeOfferingPool pool,
            BoonSwapService swapService,
            Action onFinished)
        {
            _ = room;
            if (this.uiService == null || conversation == null)
            {
                return false;
            }

            var playing = conversation;
            EventDialogTrade trade = default;
            if (swapService != null && swapService.TryPrepare(pool))
            {
                trade = new EventDialogTrade(
                    swapService.Sacrifice != null ? swapService.Sacrifice.Icon : null,
                    swapService.Sacrifice != null ? swapService.Sacrifice.DisplayName : string.Empty,
                    swapService.Replacement != null ? swapService.Replacement.Icon : null,
                    swapService.Replacement != null ? swapService.Replacement.DisplayName : string.Empty,
                    BoonSwapChoices.Prompt);
            }
            else if (swapService != null)
            {
                if (emptyConversation != null)
                {
                    playing = emptyConversation;
                }
                else
                {
                    return false;
                }
            }

            IConversationDialog dialog = new UiConversationDialog(this.uiService, trade);
            if (trade.IsShown)
            {
                dialog = new FormattedConversationDialog(dialog, swapService.Format);
            }

            this.rewards?.BindPool(pool);
            var started = this.dialogs.TryPlay(playing, dialog, () =>
            {
                this.rewards?.ClearPool(pool);
                onFinished?.Invoke();
            });
            if (!started)
            {
                this.rewards?.ClearPool(pool);
                return false;
            }

            return true;
        }
    }
}
