using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public interface IConditionBank
    {
        IReadOnlyList<ICondition> Conditions { get; }

        /// <summary>
        /// Applies <paramref name="template"/>. Returns the new copy, the winning
        /// live copy when the cap blocks a new one, or null when apply fails.
        /// Magnitude defaults to 1.
        /// </summary>
        ICondition Apply(
            IConditionTemplate template,
            object source,
            GameObject originator,
            float magnitude = 1f);

        bool Remove(ICondition condition);

        /// <summary>
        /// Strips <paramref name="condition"/> as a game effect:
        /// <see cref="ICondition.Dispel"/>, then <see cref="ICondition.Remove"/>.
        /// When the template uses <see cref="ConditionDispelStackMode.All"/>,
        /// every live copy of that template leaves the same way.
        /// </summary>
        bool Dispel(ICondition condition);

        void Clear();

        void Tick(float deltaTime);

        int Count(IConditionTemplate template);
    }
}
