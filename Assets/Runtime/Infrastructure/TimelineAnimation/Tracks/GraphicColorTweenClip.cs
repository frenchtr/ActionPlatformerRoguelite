using System;
using System.ComponentModel;
using PrimeTween;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [Serializable]
    [DisplayName("Graphic Color Clip")]
    public class GraphicColorTweenClip : PlayableAsset, ITimelineClipAsset, IPropertyPreview
    {
        [SerializeField]
        private Color from = Color.white;

        [SerializeField]
        private Color to = Color.white;

        [SerializeField]
        private Ease ease = Ease.OutQuad;

        [SerializeField]
        private AnimationCurve customCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [SerializeField]
        private ValueMode valueMode = ValueMode.Absolute;

        [SerializeField]
        private BlendMode blendMode = BlendMode.Override;

        public ClipCaps clipCaps => ClipCaps.Blending;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<GraphicColorTweenBehaviour>.Create(graph);
            var behaviour = playable.GetBehaviour();
            behaviour.From = this.from;
            behaviour.To = this.to;
            behaviour.Ease = this.ease;
            behaviour.CustomCurve = this.customCurve;
            behaviour.ValueMode = this.valueMode;
            behaviour.BlendMode = this.blendMode;
            return playable;
        }

        public void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            driver.AddFromName<Graphic>("m_Color.r");
            driver.AddFromName<Graphic>("m_Color.g");
            driver.AddFromName<Graphic>("m_Color.b");
            driver.AddFromName<Graphic>("m_Color.a");
        }

        public void ConfigureForTests(
            Color fromValue,
            Color toValue,
            Ease easeValue = Ease.Linear,
            ValueMode valueModeValue = ValueMode.Absolute,
            BlendMode blendModeValue = BlendMode.Override)
        {
            this.from = fromValue;
            this.to = toValue;
            this.ease = easeValue;
            this.valueMode = valueModeValue;
            this.blendMode = blendModeValue;
        }
    }
}
