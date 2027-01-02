using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Hides the player from enemies while the Invisibility Condition is on the bank.
    /// </summary>
    public sealed class InvisibilityHiding : MonoBehaviour, IPlayerTargetHiding
    {
        [SerializeField]
        private ConditionTemplate invisibilityTemplate;

        public bool IsHiddenFromEnemies
        {
            get
            {
                var bank = this.GetComponent<ConditionBank>()
                    ?? this.GetComponentInParent<ConditionBank>()
                    ?? this.GetComponentInChildren<ConditionBank>(true);
                if (bank == null)
                {
                    return false;
                }

                if (this.invisibilityTemplate != null)
                {
                    return bank.Count(this.invisibilityTemplate) > 0;
                }

                var conditions = bank.Conditions;
                for (var i = 0; i < conditions.Count; i++)
                {
                    var template = conditions[i]?.Template;
                    if (template != null && template.DisplayName == "Invisibility")
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
