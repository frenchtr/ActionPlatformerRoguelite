using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    /// <summary>
    /// Timeline track that animates a bound <see cref="Transform"/> via contribution-based mixing.
    /// </summary>
    [TrackColor(0.2f, 0.65f, 0.95f)]
    [TrackBindingType(typeof(Transform))]
    [TrackClipType(typeof(TransformTweenClip))]
    public class TransformTweenTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var playable = ScriptPlayable<TransformTweenMixerBehaviour>.Create(graph, inputCount);
            var mixer = playable.GetBehaviour();
            mixer.Session = TimelineAnimationSession.GetOrCreate(go);
            mixer.Director = go != null ? go.GetComponent<PlayableDirector>() : null;
            TweenMixerUtility.CaptureClipWindows(this, inputCount, out var starts, out var ends);
            mixer.ClipStarts = starts;
            mixer.ClipEnds = ends;
            return playable;
        }

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            base.GatherProperties(director, driver);

            var binding = director.GetGenericBinding(this) as Transform;
            if (binding == null)
            {
                return;
            }

            const string localPosition = "m_LocalPosition";
            const string localRotation = "m_LocalRotation";
            const string localScale = "m_LocalScale";

            driver.AddFromName<Transform>(binding.gameObject, localPosition + ".x");
            driver.AddFromName<Transform>(binding.gameObject, localPosition + ".y");
            driver.AddFromName<Transform>(binding.gameObject, localPosition + ".z");
            driver.AddFromName<Transform>(binding.gameObject, localRotation + ".x");
            driver.AddFromName<Transform>(binding.gameObject, localRotation + ".y");
            driver.AddFromName<Transform>(binding.gameObject, localRotation + ".z");
            driver.AddFromName<Transform>(binding.gameObject, localRotation + ".w");
            driver.AddFromName<Transform>(binding.gameObject, localScale + ".x");
            driver.AddFromName<Transform>(binding.gameObject, localScale + ".y");
            driver.AddFromName<Transform>(binding.gameObject, localScale + ".z");
        }
    }
}
