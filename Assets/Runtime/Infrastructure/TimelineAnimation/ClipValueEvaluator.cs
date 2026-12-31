using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Interpolation;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// Builds absolute contribution values from clip authoring and rest pose.
    /// </summary>
    public static class ClipValueEvaluator
    {
        public static float EvaluateFloat(
            float from,
            float to,
            float normalizedTime,
            in EaseSettings ease,
            ValueMode valueMode,
            float rest)
        {
            var eased = EaseEvaluator.Evaluate(normalizedTime, ease);
            var raw = FloatInterpolator.Instance.Lerp(from, to, eased);
            return valueMode == ValueMode.Absolute ? raw : rest + raw;
        }

        public static Vector2 EvaluateVector2(
            Vector2 from,
            Vector2 to,
            float normalizedTime,
            in EaseSettings ease,
            ValueMode valueMode,
            Vector2 rest)
        {
            var eased = EaseEvaluator.Evaluate(normalizedTime, ease);
            var raw = Vector2Interpolator.Instance.Lerp(from, to, eased);
            return valueMode == ValueMode.Absolute ? raw : rest + raw;
        }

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

        public static Color EvaluateColor(
            Color from,
            Color to,
            float normalizedTime,
            in EaseSettings ease,
            ValueMode valueMode,
            Color rest)
        {
            var eased = EaseEvaluator.Evaluate(normalizedTime, ease);
            var raw = ColorInterpolator.Instance.Lerp(from, to, eased);
            return valueMode == ValueMode.Absolute ? raw : rest + raw;
        }

        public static float ToContributionValue(float absoluteValue, float rest, BlendMode blendMode)
        {
            return blendMode == BlendMode.Additive ? absoluteValue - rest : absoluteValue;
        }

        public static Vector2 ToContributionValue(Vector2 absoluteValue, Vector2 rest, BlendMode blendMode)
        {
            return blendMode == BlendMode.Additive ? absoluteValue - rest : absoluteValue;
        }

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

        public static Color ToContributionValue(Color absoluteValue, Color rest, BlendMode blendMode)
        {
            return blendMode == BlendMode.Additive ? absoluteValue - rest : absoluteValue;
        }
    }
}
