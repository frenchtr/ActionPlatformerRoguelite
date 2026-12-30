using System;
using System.ComponentModel;
using PrimeTween;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    /// <summary>
    /// Authored tween clip for local transform position, rotation (euler), or scale.
    /// </summary>
    [Serializable]
    [DisplayName("Transform Tween Clip")]
    public class TransformTweenClip : PlayableAsset, ITimelineClipAsset, IPropertyPreview
    {
        [SerializeField]
        private TransformChannel channel = TransformChannel.Position;

        [SerializeField]
        private Vector3 from;

        [SerializeField]
        private Vector3 to;

        [SerializeField]
        private Ease ease = Ease.OutQuad;

        [SerializeField]
        private AnimationCurve customCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [SerializeField]
        private ValueMode valueMode = ValueMode.Absolute;

        [SerializeField]
        private BlendMode blendMode = BlendMode.Override;

        public TransformChannel Channel => this.channel;

        public ClipCaps clipCaps => ClipCaps.Blending;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<TransformTweenBehaviour>.Create(graph);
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
            const string localPosition = "m_LocalPosition";
            const string localRotation = "m_LocalRotation";
            const string localScale = "m_LocalScale";

            driver.AddFromName<Transform>(localPosition + ".x");
            driver.AddFromName<Transform>(localPosition + ".y");
            driver.AddFromName<Transform>(localPosition + ".z");
            driver.AddFromName<Transform>(localRotation + ".x");
            driver.AddFromName<Transform>(localRotation + ".y");
            driver.AddFromName<Transform>(localRotation + ".z");
            driver.AddFromName<Transform>(localRotation + ".w");
            driver.AddFromName<Transform>(localScale + ".x");
            driver.AddFromName<Transform>(localScale + ".y");
            driver.AddFromName<Transform>(localScale + ".z");
        }

        /// <summary>
        /// Test/helper mutator for building clips in code.
        /// </summary>
        public void ConfigureForTests(
            TransformChannel channelValue,
            Vector3 fromValue,
            Vector3 toValue,
            Ease easeValue = Ease.Linear,
            ValueMode valueModeValue = ValueMode.Absolute,
            BlendMode blendModeValue = BlendMode.Override,
            AnimationCurve curve = null)
        {
            this.channel = channelValue;
            this.from = fromValue;
            this.to = toValue;
            this.ease = easeValue;
            this.customCurve = curve ?? AnimationCurve.Linear(0f, 0f, 1f, 1f);
            this.valueMode = valueModeValue;
            this.blendMode = blendModeValue;
        }
    }
}
