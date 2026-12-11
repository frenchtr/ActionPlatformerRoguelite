using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Fails the cast when the owner reports <see cref="IAbilitySuppression.IsSuppressed"/>.
    /// Passes when the owner has no suppressor.
    /// </summary>
    public sealed class SuppressedCondition : MonoBehaviour, IAbilityCondition
    {
        public bool Evaluate(AbilityContext context)
        {
            var owner = context?.Owner;
            if (owner == null)
            {
                return true;
            }

            var suppression = owner.GetComponent<IAbilitySuppression>()
                ?? owner.GetComponentInParent<IAbilitySuppression>();
            return suppression == null || !suppression.IsSuppressed;
        }
    }
}
