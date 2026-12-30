using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialog
{
    public sealed class UiConversationDialog : IConversationDialog
    {
        private readonly IUIService uiService;
        private readonly EventDialogTrade trade;

        public UiConversationDialog(IUIService uiService, EventDialogTrade trade = default)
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
