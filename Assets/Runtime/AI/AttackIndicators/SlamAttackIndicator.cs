using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>Ground/leap/barrage slam wind-up attack indicator (red).</summary>
    public sealed class SlamAttackIndicator : BoxAttackIndicator
    {
        public SlamAttackIndicator(DualLayerBoxAttackIndicator indicator, Color color)
            : base(indicator, color)
        {
        }
    }
}
