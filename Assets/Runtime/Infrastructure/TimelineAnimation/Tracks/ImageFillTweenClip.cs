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
    [DisplayName("Image Fill Amount Clip")]
    public class ImageFillTweenClip : PlayableAsset, ITimelineClipAsset, IPropertyPreview
    {
        [SerializeField]
        private float from;

        [SerializeField]
        private float to = 1f;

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
            var playable = ScriptPlayable<ImageFillTweenBehaviour>.Create(graph);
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
            driver.AddFromName<Image>("m_FillAmount");
        }

        public void ConfigureForTests(
            float fromValue,
            float toValue,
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
