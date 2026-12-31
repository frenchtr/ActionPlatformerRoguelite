using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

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
