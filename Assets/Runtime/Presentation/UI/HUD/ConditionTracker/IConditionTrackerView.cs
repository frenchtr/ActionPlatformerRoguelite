using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ConditionTracker
{
    public interface IConditionTrackerView
    {
        void Show(IReadOnlyList<ConditionIconState> positive, IReadOnlyList<ConditionIconState> negative);
    }
}
