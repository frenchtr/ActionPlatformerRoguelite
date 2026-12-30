using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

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
            playable.GetBehaviour().Session = TimelineAnimationSession.GetOrCreate(go);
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
