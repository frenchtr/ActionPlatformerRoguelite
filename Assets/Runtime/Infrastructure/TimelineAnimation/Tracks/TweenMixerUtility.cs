using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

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

        public static void CaptureClipWindows(TrackAsset track, int inputCount, out double[] starts, out double[] ends)
        {
            starts = new double[inputCount];
            ends = new double[inputCount];
            if (track == null)
            {
                return;
            }

            var index = 0;
            foreach (var clip in track.GetClips())
            {
                if (index >= inputCount)
                {
                    break;
                }

                starts[index] = clip.start;
                ends[index] = clip.end;
                index++;
            }
        }

        /// <summary>
        /// Timeline drops clip weight at the clip end, and a jump straight to that
        /// end never advances the clip playable. Hold the end pose when the director
        /// is on or past the clip end and no other clip on the track is active.
        /// </summary>
        public static float GetClipWeight(
            Playable mixer,
            int index,
            PlayableDirector director,
            double[] clipStarts,
            double[] clipEnds)
        {
            var weight = mixer.GetInputWeight(index);
            if (weight > 0f)
            {
                return weight;
            }

            if (HasActiveInput(mixer))
            {
                return 0f;
            }

            var input = mixer.GetInput(index);
            if (!input.IsValid())
            {
                return 0f;
            }

            var directorTime = director != null ? director.time : mixer.GetTime();
            if (clipStarts != null
                && clipEnds != null
                && index < clipStarts.Length
                && index < clipEnds.Length
                && directorTime > clipStarts[index] + 1e-6
                && directorTime + 1e-5 >= clipEnds[index])
            {
                return 1f;
            }

            var duration = input.GetDuration();
            if (duration > 0.0 && input.GetTime() + 1e-6 >= duration)
            {
                return 1f;
            }

            return 0f;
        }

        public static float GetSampleNormalizedTime(Playable mixer, int index, Playable input)
        {
            if (mixer.GetInputWeight(index) <= 0f)
            {
                return 1f;
            }

            return GetNormalizedTime(input);
        }

        private static bool HasActiveInput(Playable mixer)
        {
            var inputCount = mixer.GetInputCount();
            for (var i = 0; i < inputCount; i++)
            {
                if (mixer.GetInputWeight(i) > 0f)
                {
                    return true;
                }
            }

            return false;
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
