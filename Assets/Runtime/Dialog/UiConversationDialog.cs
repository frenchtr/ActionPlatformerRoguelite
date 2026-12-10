using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog
{
    public sealed class UiConversationDialog : IConversationDialog
    {
        private readonly IUIService uiService;

        public UiConversationDialog(IUIService uiService)
        {
            this.uiService = uiService;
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
                    verb);
        }
    }
}
