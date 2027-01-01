using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Registers condition templates that should apply when this entity scores a kill.
    /// </summary>
    public interface IConditionOnKillRelay
    {
        /// <summary>
        /// Registers a delayed apply. The kill later uses the stored template,
        /// source, originator, and Magnitude so it matches a direct apply.
        /// </summary>
        void Add(
            IConditionTemplate template,
            object source,
            GameObject originator,
            float magnitude = 1f);

        void Clear();
    }
}
