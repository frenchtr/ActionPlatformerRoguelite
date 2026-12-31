using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators
{
    /// <summary>
    /// Shared dual-layer attack indicator presentation knobs (alphas, grow, impact flash).
    /// </summary>
    [Serializable]
    public struct AttackIndicatorPresentationSettings
    {
        [Range(0.05f, 1f)]
        public float OuterAlpha;

        [Range(0.05f, 1f)]
        public float InnerAlpha;

        [Range(0.05f, 0.95f)]
        public float InnerStartScale;

        public Color ImpactFlashColor;

        public float ImpactFlashDuration;

        public static AttackIndicatorPresentationSettings Default => new()
        {
            OuterAlpha = 0.22f,
            InnerAlpha = 0.75f,
            InnerStartScale = 0.2f,
            ImpactFlashColor = Color.white,
            ImpactFlashDuration = 0.08f,
        };
    }
}
