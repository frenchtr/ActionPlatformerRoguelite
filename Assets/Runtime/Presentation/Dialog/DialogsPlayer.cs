using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Application.Dialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialog
{
    /// <summary>
    /// Plays conversations. Invoke nodes call Rewards or Trade; Dialogs does not grant.
    /// </summary>
    public sealed class DialogsPlayer : IDialogs
    {
        private ConversationPlayer player;

        public bool IsPlaying => this.player != null && this.player.IsRunning;

        public ConversationPlayer Active => this.player;

        public bool TryPlay(
            ConversationAsset conversation,
            IConversationDialog dialog,
            Action onFinished)
        {
            this.player = new ConversationPlayer();
            return this.player.TryStart(conversation, dialog, onFinished);
        }
    }
}
