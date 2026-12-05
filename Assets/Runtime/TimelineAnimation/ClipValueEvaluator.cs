using TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Interpolation;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation
{
    /// <summary>
    /// Builds absolute contribution values from clip authoring and rest pose.
    /// </summary>
    public static class ClipValueEvaluator
    {
        public static Vector3 EvaluateVector3(
            Vector3 from,
            Vector3 to,
            float normalizedTime,
            in EaseSettings ease,
            ValueMode valueMode,
            Vector3 rest)
        {
            var eased = EaseEvaluator.Evaluate(normalizedTime, ease);
            var raw = Vector3Interpolator.Instance.Lerp(from, to, eased);
            return valueMode == ValueMode.Absolute ? raw : rest + raw;
        }

        public static Quaternion EvaluateQuaternion(
            Vector3 fromEuler,
            Vector3 toEuler,
            float normalizedTime,
            in EaseSettings ease,
            ValueMode valueMode,
            Quaternion rest)
        {
            var eased = EaseEvaluator.Evaluate(normalizedTime, ease);
            var from = Quaternion.Euler(fromEuler);
            var to = Quaternion.Euler(toEuler);
            var raw = QuaternionInterpolator.Instance.Lerp(from, to, eased);
            return valueMode == ValueMode.Absolute ? raw : rest * raw;
        }

        /// <summary>
        /// Converts an absolute evaluated value into the stored contribution payload
        /// (absolute for override, rest-relative delta for additive).
        /// </summary>
        public static Vector3 ToContributionValue(Vector3 absoluteValue, Vector3 rest, BlendMode blendMode)
        {
            return blendMode == BlendMode.Additive ? absoluteValue - rest : absoluteValue;
        }

        public static Quaternion ToContributionValue(Quaternion absoluteValue, Quaternion rest, BlendMode blendMode)
        {
            return blendMode == BlendMode.Additive
                ? Quaternion.Inverse(rest) * absoluteValue
                : absoluteValue;
        }
    }
}
