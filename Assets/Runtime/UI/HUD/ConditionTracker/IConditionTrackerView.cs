using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ConditionTracker
{
    public interface IConditionTrackerView
    {
        void Show(IReadOnlyList<ConditionIconState> positive, IReadOnlyList<ConditionIconState> negative);
    }
}
