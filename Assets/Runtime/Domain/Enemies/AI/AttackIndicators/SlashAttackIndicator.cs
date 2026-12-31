using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators
{
    /// <summary>Melee slash wind-up attack indicator (amber).</summary>
    public sealed class SlashAttackIndicator : BoxAttackIndicator
    {
        public SlashAttackIndicator(DualLayerBoxAttackIndicator indicator, Color color)
            : base(indicator, color)
        {
        }
    }
}
