using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [TrackColor(0.85f, 0.35f, 0.55f)]
    [TrackBindingType(typeof(Image))]
    [TrackClipType(typeof(ImageFillTweenClip))]
    public class ImageFillTweenTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var playable = ScriptPlayable<ImageFillTweenMixerBehaviour>.Create(graph, inputCount);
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
            var binding = director.GetGenericBinding(this) as Image;
            if (binding == null)
            {
                return;
            }

            driver.AddFromName<Image>(binding.gameObject, "m_FillAmount");
        }
    }
}
