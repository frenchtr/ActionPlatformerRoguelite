using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine;
using UnityEngine.Playables;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    /// <summary>
    /// Shared helpers for contribution-based tween track mixers.
    /// </summary>
    public static class TweenMixerUtility
    {
        public static float GetNormalizedTime(Playable input)
        {
            var duration = input.GetDuration();
            var normalized = duration > 0.0 ? (float)(input.GetTime() / duration) : 0f;
            return Mathf.Clamp01(normalized);
        }

        public static void FlushOrRestoreFloat(
            AnimationContributionBuffer buffer,
            PropertyKey key,
            float rest,
            IAnimatedProperty<float> property,
            bool touched)
        {
            if (touched)
            {
                buffer.FlushFloat(key, rest, property);
                return;
            }

            if (!buffer.HasFloatContributions(key))
            {
                property.Write(rest);
            }
        }

        public static void FlushOrRestoreVector2(
            AnimationContributionBuffer buffer,
            PropertyKey key,
            Vector2 rest,
            IAnimatedProperty<Vector2> property,
            bool touched)
        {
            if (touched)
            {
                buffer.FlushVector2(key, rest, property);
                return;
            }

            if (!buffer.HasVector2Contributions(key))
            {
                property.Write(rest);
            }
        }

        public static void FlushOrRestoreVector3(
            AnimationContributionBuffer buffer,
            PropertyKey key,
            Vector3 rest,
            IAnimatedProperty<Vector3> property,
            bool touched)
        {
            if (touched)
            {
                buffer.FlushVector3(key, rest, property);
                return;
            }

            if (!buffer.HasVector3Contributions(key))
            {
                property.Write(rest);
            }
        }

        public static void FlushOrRestoreQuaternion(
            AnimationContributionBuffer buffer,
            PropertyKey key,
            Quaternion rest,
            IAnimatedProperty<Quaternion> property,
            bool touched)
        {
            if (touched)
            {
                buffer.FlushQuaternion(key, rest, property);
                return;
            }

            if (!buffer.HasQuaternionContributions(key))
            {
                property.Write(rest);
            }
        }

        public static void FlushOrRestoreColor(
            AnimationContributionBuffer buffer,
            PropertyKey key,
            Color rest,
            IAnimatedProperty<Color> property,
            bool touched)
        {
            if (touched)
            {
                buffer.FlushColor(key, rest, property);
                return;
            }

            if (!buffer.HasColorContributions(key))
            {
                property.Write(rest);
            }
        }

        public static TBehaviour GetBehaviour<TBehaviour>(Playable input) where TBehaviour : class, IPlayableBehaviour, new()
        {
            if (input.GetPlayableType() != typeof(TBehaviour))
            {
                return null;
            }

            var scriptPlayable = (ScriptPlayable<TBehaviour>)input;
            return scriptPlayable.GetBehaviour();
        }
    }
}
