using System;
using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// PrimeTween-inspired easing configuration evaluated without allocating a live tween.
    /// </summary>
    [Serializable]
    public struct EaseSettings
    {
        [Tooltip("PrimeTween ease. Use Custom with a curve, or pick an explicit ease (avoid Default).")]
        public Ease Ease;

        [Tooltip("Used when Ease is Custom. Evaluated with AnimationCurve.Evaluate.")]
        public AnimationCurve CustomCurve;

        public static EaseSettings Linear => new EaseSettings
        {
            Ease = Ease.Linear,
            CustomCurve = null,
        };

        public EaseSettings(Ease ease, AnimationCurve customCurve = null)
        {
            this.Ease = ease;
            this.CustomCurve = customCurve;
        }
    }
}
