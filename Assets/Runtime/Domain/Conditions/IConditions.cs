using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Conditions owner. Apply, query, and clear Conditions.
    /// </summary>
    public interface IConditions
    {
        IConditionBank Bank { get; }

        ICondition Apply(
            IConditionTemplate template,
            object source,
            GameObject originator,
            float magnitude = 1f);

        void Clear();
    }
}
