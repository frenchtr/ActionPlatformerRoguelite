using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Dialog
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
