using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs
{
    public interface IConversationDialog
    {
        bool TryShow(
            Speaker speaker,
            string line,
            string verb,
            IReadOnlyList<string> options,
            IReadOnlyList<string> replies,
            Action<int> onChosen);
    }
}
