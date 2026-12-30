using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [TrackColor(0.95f, 0.55f, 0.35f)]
    [TrackBindingType(typeof(Graphic))]
    [TrackClipType(typeof(GraphicColorTweenClip))]
    public class GraphicColorTweenTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var playable = ScriptPlayable<GraphicColorTweenMixerBehaviour>.Create(graph, inputCount);
            playable.GetBehaviour().Session = TimelineAnimationSession.GetOrCreate(go);
            return playable;
        }

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            base.GatherProperties(director, driver);
            var binding = director.GetGenericBinding(this) as Graphic;
            if (binding == null)
            {
                return;
            }

            driver.AddFromName<Graphic>(binding.gameObject, "m_Color.r");
            driver.AddFromName<Graphic>(binding.gameObject, "m_Color.g");
            driver.AddFromName<Graphic>(binding.gameObject, "m_Color.b");
            driver.AddFromName<Graphic>(binding.gameObject, "m_Color.a");
        }
    }
}
