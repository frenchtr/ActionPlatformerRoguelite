using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs
{
    public sealed class UiConversationDialog : IConversationDialog
    {
        private readonly UIService uiService;
        private readonly EventDialogTrade trade;

        public UiConversationDialog(UIService uiService, EventDialogTrade trade = default)
        {
            this.uiService = uiService;
            this.trade = trade;
        }

        public bool TryShow(
            Speaker speaker,
            string line,
            string verb,
            IReadOnlyList<string> options,
            IReadOnlyList<string> replies,
            Action<int> onChosen)
        {
            return this.uiService != null
                && this.uiService.PushEventDialog(
                    line,
                    options,
                    onChosen,
                    replies,
                    speaker != null ? speaker.DisplayName : string.Empty,
                    speaker != null ? speaker.Role : string.Empty,
                    verb,
                    this.trade);
        }
    }
}
