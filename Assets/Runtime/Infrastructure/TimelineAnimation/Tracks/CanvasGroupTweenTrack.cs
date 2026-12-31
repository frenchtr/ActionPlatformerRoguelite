using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [TrackColor(0.35f, 0.75f, 0.55f)]
    [TrackBindingType(typeof(CanvasGroup))]
    [TrackClipType(typeof(CanvasGroupTweenClip))]
    public class CanvasGroupTweenTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var playable = ScriptPlayable<CanvasGroupTweenMixerBehaviour>.Create(graph, inputCount);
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
            var binding = director.GetGenericBinding(this) as CanvasGroup;
            if (binding == null)
            {
                return;
            }

            driver.AddFromName<CanvasGroup>(binding.gameObject, "m_Alpha");
        }
    }
}
