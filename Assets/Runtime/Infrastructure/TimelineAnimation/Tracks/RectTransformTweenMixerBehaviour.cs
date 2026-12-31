using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine;
using UnityEngine.Playables;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    public class RectTransformTweenMixerBehaviour : PlayableBehaviour
    {
        private RectAnchoredPositionProperty anchoredPositionProperty;
        private RectSizeDeltaProperty sizeDeltaProperty;
        private bool touchedAnchoredPosition;
        private bool touchedSizeDelta;
        private bool authoredAnchoredPosition;
        private bool authoredSizeDelta;

        public TimelineAnimationSession Session { get; set; }

        public PlayableDirector Director { get; set; }

        public double[] ClipStarts { get; set; }

        public double[] ClipEnds { get; set; }

        public override void OnGraphStart(Playable playable)
        {
            this.Session?.ResetRestPoses();
            this.anchoredPositionProperty = null;
            this.sizeDeltaProperty = null;
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            this.Session?.Buffer.BeginFrame(info.frameId);
            this.touchedAnchoredPosition = false;
            this.touchedSizeDelta = false;
            this.authoredAnchoredPosition = false;
            this.authoredSizeDelta = false;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var rect = playerData as RectTransform;
            if (rect == null || this.Session == null)
            {
                return;
            }

            if (this.anchoredPositionProperty == null)
            {
                this.anchoredPositionProperty = new RectAnchoredPositionProperty(rect);
            }

            if (this.sizeDeltaProperty == null)
            {
                this.sizeDeltaProperty = new RectSizeDeltaProperty(rect);
            }

            var targetId = rect.GetEntityId();
            var buffer = this.Session.Buffer;
            var anchoredKey = new PropertyKey(targetId, AnimatedPropertyKind.RectAnchoredPosition);
            var sizeKey = new PropertyKey(targetId, AnimatedPropertyKind.RectSizeDelta);
            var anchoredRest = this.Session.GetOrCaptureVector2(anchoredKey, rect.anchoredPosition);
            var sizeRest = this.Session.GetOrCaptureVector2(sizeKey, rect.sizeDelta);

            var inputCount = playable.GetInputCount();
            for (var i = 0; i < inputCount; i++)
            {
                var input = playable.GetInput(i);
                if (!input.IsValid())
                {
                    continue;
                }

                var behaviour = TweenMixerUtility.GetBehaviour<RectTransformTweenBehaviour>(input);
                if (behaviour == null)
                {
                    continue;
                }

                var kind = RectTransformChannelUtil.ToPropertyKind(behaviour.Channel);
                if (behaviour.Channel == RectTransformChannel.SizeDelta)
                {
                    this.authoredSizeDelta = true;
                }
                else
                {
                    this.authoredAnchoredPosition = true;
                }

                var weight = TweenMixerUtility.GetClipWeight(playable, i, this.Director, this.ClipStarts, this.ClipEnds);
                if (weight <= 0f)
                {
                    continue;
                }

                var normalized = TweenMixerUtility.GetSampleNormalizedTime(playable, i, input);
                var rest = behaviour.Channel == RectTransformChannel.SizeDelta ? sizeRest : anchoredRest;
                var absolute = ClipValueEvaluator.EvaluateVector2(
                    behaviour.From,
                    behaviour.To,
                    normalized,
                    behaviour.CreateEaseSettings(),
                    behaviour.ValueMode,
                    rest);
                var contribution = ClipValueEvaluator.ToContributionValue(absolute, rest, behaviour.BlendMode);
                var key = new PropertyKey(targetId, kind);
                buffer.PushVector2(key, contribution, weight, behaviour.BlendMode);

                if (behaviour.Channel == RectTransformChannel.SizeDelta)
                {
                    this.touchedSizeDelta = true;
                }
                else
                {
                    this.touchedAnchoredPosition = true;
                }
            }

            if (this.authoredAnchoredPosition)
            {
                TweenMixerUtility.FlushOrRestoreVector2(
                    buffer,
                    anchoredKey,
                    anchoredRest,
                    this.anchoredPositionProperty,
                    this.touchedAnchoredPosition);
            }

            if (this.authoredSizeDelta)
            {
                TweenMixerUtility.FlushOrRestoreVector2(
                    buffer,
                    sizeKey,
                    sizeRest,
                    this.sizeDeltaProperty,
                    this.touchedSizeDelta);
            }
        }
    }
}
