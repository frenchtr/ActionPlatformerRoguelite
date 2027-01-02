using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public interface IConditionTemplate
    {
        string Id { get; }

        string DisplayName { get; }

        string Description { get; }

        ConditionPolarity Polarity { get; }

        Sprite Icon { get; }

        /// <summary>
        /// When true, the condition tracker does not show this condition.
        /// The condition still applies.
        /// </summary>
        bool Hidden { get; }

        float Duration { get; }

        int MaxStacks { get; }

        ConditionStackRefreshMode StackRefreshMode { get; }

        ICondition Create(GameObject source, IConditionBank bank);
    }
}
