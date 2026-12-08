using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>Melee slash wind-up attack indicator (amber).</summary>
    public sealed class SlashAttackIndicator : BoxAttackIndicator
    {
        public SlashAttackIndicator(AimShapeAttackIndicator indicator, Color color)
            : base(indicator, color)
        {
        }
    }
}
