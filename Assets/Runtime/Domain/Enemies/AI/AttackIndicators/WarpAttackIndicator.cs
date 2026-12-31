using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators
{
    /// <summary>Warp destination marker attack indicator (cyan family).</summary>
    public sealed class WarpAttackIndicator : BoxAttackIndicator
    {
        public WarpAttackIndicator(DualLayerBoxAttackIndicator indicator, Color color)
            : base(indicator, color)
        {
        }
    }
}
