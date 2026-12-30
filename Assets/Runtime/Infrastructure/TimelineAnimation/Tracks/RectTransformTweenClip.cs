using System;
using System.ComponentModel;
using PrimeTween;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [Serializable]
    [DisplayName("RectTransform Tween Clip")]
    public class RectTransformTweenClip : PlayableAsset, ITimelineClipAsset, IPropertyPreview
    {
        [SerializeField]
        private RectTransformChannel channel = RectTransformChannel.AnchoredPosition;

        [SerializeField]
        private Vector2 from;

        [SerializeField]
        private Vector2 to;

        [SerializeField]
        private Ease ease = Ease.OutQuad;

        [SerializeField]
        private AnimationCurve customCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [SerializeField]
        private ValueMode valueMode = ValueMode.Absolute;

        [SerializeField]
        private BlendMode blendMode = BlendMode.Override;

        public RectTransformChannel Channel => this.channel;

        public ClipCaps clipCaps => ClipCaps.Blending;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<RectTransformTweenBehaviour>.Create(graph);
            var behaviour = playable.GetBehaviour();
            behaviour.Channel = this.channel;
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
            driver.AddFromName<RectTransform>("m_AnchoredPosition.x");
            driver.AddFromName<RectTransform>("m_AnchoredPosition.y");
            driver.AddFromName<RectTransform>("m_SizeDelta.x");
            driver.AddFromName<RectTransform>("m_SizeDelta.y");
        }

        public void ConfigureForTests(
            RectTransformChannel channelValue,
            Vector2 fromValue,
            Vector2 toValue,
            Ease easeValue = Ease.Linear,
            ValueMode valueModeValue = ValueMode.Absolute,
            BlendMode blendModeValue = BlendMode.Override)
        {
            this.channel = channelValue;
            this.from = fromValue;
            this.to = toValue;
            this.ease = easeValue;
            this.valueMode = valueModeValue;
            this.blendMode = blendModeValue;
        }
    }
}
