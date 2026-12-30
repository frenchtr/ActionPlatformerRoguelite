using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// Deterministic easing evaluation without creating PrimeTween runtime instances.
    /// </summary>
    public static class EaseEvaluator
    {
        /// <summary>
        /// Evaluates <paramref name="normalizedTime"/> in [0, 1] to an eased factor.
        /// <see cref="Ease.Default"/> maps to <see cref="Ease.Linear"/> so evaluation
        /// does not depend on <c>PrimeTweenManager</c>.
        /// </summary>
        public static float Evaluate(float normalizedTime, in EaseSettings settings)
        {
            var t = Mathf.Clamp01(normalizedTime);

            if (settings.Ease == Ease.Custom)
            {
                if (settings.CustomCurve == null || settings.CustomCurve.length < 2)
                {
                    return t;
                }

                return settings.CustomCurve.Evaluate(t);
            }

            var ease = settings.Ease == Ease.Default ? Ease.Linear : settings.Ease;
            return Easing.Evaluate(t, ease);
        }
    }
}
