using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Dialogs;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs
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
