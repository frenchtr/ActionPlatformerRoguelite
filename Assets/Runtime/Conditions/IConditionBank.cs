using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    public interface IConditionBank
    {
        IReadOnlyList<ICondition> Conditions { get; }

        void Apply(IConditionTemplate template, GameObject source);

        bool Remove(ICondition condition);

        /// <summary>
        /// Strips <paramref name="condition"/> as a game effect:
        /// <see cref="ICondition.OnDispelled"/>, then <see cref="ICondition.OnRemoved"/>.
        /// </summary>
        bool Dispel(ICondition condition);

        void Clear();

        void Tick(float deltaTime);

        int CountByTemplateId(string templateId);
    }
}
