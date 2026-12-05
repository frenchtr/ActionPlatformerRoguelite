using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>Charge-lane wind-up attack indicator (cyan).</summary>
    public sealed class ChargeAttackIndicator : BoxAttackIndicator
    {
        public ChargeAttackIndicator(DualLayerBoxAttackIndicator indicator, Color color)
            : base(indicator, color)
        {
        }
    }
}
