using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public interface IConditionTemplate
    {
        /// <summary>
        /// Asset name. Identity is the template asset itself.
        /// </summary>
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

        float TickInterval { get; }

        int MaxStacks { get; }

        ConditionStackRefreshMode StackRefreshMode { get; }

        ConditionDispelStackMode DispelStackMode { get; }

        bool PersistsUntilRemoved { get; }

        ICondition Create(object source, GameObject originator, IConditionBank bank, float magnitude);
    }
}
