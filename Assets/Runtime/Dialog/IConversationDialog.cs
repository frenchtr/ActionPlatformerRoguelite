using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog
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
