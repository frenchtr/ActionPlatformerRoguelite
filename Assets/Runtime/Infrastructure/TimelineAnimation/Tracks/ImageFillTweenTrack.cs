using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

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
            playable.GetBehaviour().Session = TimelineAnimationSession.GetOrCreate(go);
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
