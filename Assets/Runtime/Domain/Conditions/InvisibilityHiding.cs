using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Hides the player from enemies while the Invisibility Condition is on the bank.
    /// </summary>
    public sealed class InvisibilityHiding : MonoBehaviour, IPlayerTargetHiding
    {
        public bool IsHiddenFromEnemies
        {
            get
            {
                var bank = this.GetComponent<ConditionBank>()
                    ?? this.GetComponentInParent<ConditionBank>()
                    ?? this.GetComponentInChildren<ConditionBank>(true);
                return bank != null && bank.CountByTemplateId(InvisibilityIds.TemplateId) > 0;
            }
        }
    }
}
