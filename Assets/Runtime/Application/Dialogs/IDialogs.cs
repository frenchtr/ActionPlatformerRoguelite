using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Dialogs
{
    /// <summary>
    /// Dialogs owner. Plays a conversation. Invokes go to Rewards or Trade.
    /// </summary>
    public interface IDialogs
    {
        bool IsPlaying { get; }

        bool TryPlay(
            ConversationAsset conversation,
            IConversationDialog dialog,
            Action onFinished);
    }
}
