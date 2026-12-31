using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker
{
    public interface IConditionTrackerView
    {
        void Show(IReadOnlyList<ConditionIconState> positive, IReadOnlyList<ConditionIconState> negative);
    }
}
