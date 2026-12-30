using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [TrackColor(0.55f, 0.45f, 0.9f)]
    [TrackBindingType(typeof(RectTransform))]
    [TrackClipType(typeof(RectTransformTweenClip))]
    public class RectTransformTweenTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var playable = ScriptPlayable<RectTransformTweenMixerBehaviour>.Create(graph, inputCount);
            playable.GetBehaviour().Session = TimelineAnimationSession.GetOrCreate(go);
            return playable;
        }

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            base.GatherProperties(director, driver);
            var binding = director.GetGenericBinding(this) as RectTransform;
            if (binding == null)
            {
                return;
            }

            driver.AddFromName<RectTransform>(binding.gameObject, "m_AnchoredPosition.x");
            driver.AddFromName<RectTransform>(binding.gameObject, "m_AnchoredPosition.y");
            driver.AddFromName<RectTransform>(binding.gameObject, "m_SizeDelta.x");
            driver.AddFromName<RectTransform>(binding.gameObject, "m_SizeDelta.y");
        }
    }
}
