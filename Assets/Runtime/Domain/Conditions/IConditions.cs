using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Conditions owner. Apply, query, and clear Conditions.
    /// </summary>
    public interface IConditions
    {
        IConditionBank Bank { get; }

        void Apply(IConditionTemplate template, GameObject source);

        void Clear();
    }
}
