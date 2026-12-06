using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    public interface IConditionTemplate
    {
        string Id { get; }

        ConditionPolarity Polarity { get; }

        Sprite Icon { get; }

        float Duration { get; }

        int MaxStacks { get; }

        ConditionStackRefreshMode StackRefreshMode { get; }

        ICondition Create(GameObject source, IConditionBank bank);
    }
}
