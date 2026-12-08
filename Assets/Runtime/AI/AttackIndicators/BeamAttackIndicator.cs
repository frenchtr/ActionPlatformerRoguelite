using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>Arena beam wind-up attack indicator (purple).</summary>
    public sealed class BeamAttackIndicator : BoxAttackIndicator
    {
        public BeamAttackIndicator(AimBoxAttackIndicator indicator, Color color)
            : base(indicator, color)
        {
        }
    }
}
