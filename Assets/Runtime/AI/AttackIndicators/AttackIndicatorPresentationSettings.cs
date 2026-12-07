using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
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

        public Color DefenseWindowColor;

        [Range(0.08f, 0.35f)]
        public float DefenseBandThickness;

        public float DefenseColorShiftDuration;

        public static AttackIndicatorPresentationSettings Default => new()
        {
            OuterAlpha = 0.22f,
            InnerAlpha = 0.75f,
            InnerStartScale = 0.2f,
            ImpactFlashColor = Color.white,
            ImpactFlashDuration = 0.08f,
            DefenseWindowColor = new Color(0.85f, 0.95f, 1f, 1f),
            DefenseBandThickness = 0.16f,
            DefenseColorShiftDuration = 0.06f,
        };

        /// <summary>
        /// Cool-white defense mark. A zeroed serialized color keeps the default so older prefabs still read.
        /// </summary>
        public Color ResolvedDefenseWindowColor =>
            this.DefenseWindowColor.a <= 0f && this.DefenseWindowColor.maxColorComponent <= 0f
                ? new Color(0.85f, 0.95f, 1f, 1f)
                : this.DefenseWindowColor;

        /// <summary>
        /// World-space height of the top-edge defense timer. Non-positive values keep the default stripe.
        /// </summary>
        public float ResolvedDefenseBandThickness =>
            this.DefenseBandThickness > 0f ? this.DefenseBandThickness : 0.16f;
    }
}
