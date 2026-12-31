using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine;
using UnityEngine.Playables;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    /// <summary>
    /// Evaluates transform tween clips into the shared contribution buffer and flushes results.
    /// </summary>
    public class TransformTweenMixerBehaviour : PlayableBehaviour
    {
        private LocalPositionProperty positionProperty;
        private LocalRotationProperty rotationProperty;
        private LocalScaleProperty scaleProperty;
        private bool touchedPosition;
        private bool touchedRotation;
        private bool touchedScale;

        public TimelineAnimationSession Session { get; set; }

        public PlayableDirector Director { get; set; }

        public double[] ClipStarts { get; set; }

        public double[] ClipEnds { get; set; }

        public override void OnGraphStart(Playable playable)
        {
            this.Session?.ResetRestPoses();
            this.positionProperty = null;
            this.rotationProperty = null;
            this.scaleProperty = null;
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            this.Session?.Buffer.BeginFrame(info.frameId);
            this.touchedPosition = false;
            this.touchedRotation = false;
            this.touchedScale = false;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var transform = playerData as Transform;
            if (transform == null || this.Session == null)
            {
                return;
            }

            var rest = this.Session.GetOrCaptureTransformRest(transform);
            var buffer = this.Session.Buffer;
            var targetId = transform.GetEntityId();

            this.EnsureProperties(transform);

            var authoredPosition = false;
            var authoredScale = false;
            var authoredRotation = false;

            var inputCount = playable.GetInputCount();
            for (var i = 0; i < inputCount; i++)
            {
                var input = playable.GetInput(i);
                if (!input.IsValid())
                {
                    continue;
                }

                var behaviour = TweenMixerUtility.GetBehaviour<TransformTweenBehaviour>(input);
                if (behaviour == null)
                {
                    continue;
                }

                switch (behaviour.Channel)
                {
                    case TransformChannel.Position:
                        authoredPosition = true;
                        break;
                    case TransformChannel.Scale:
                        authoredScale = true;
                        break;
                    case TransformChannel.Rotation:
                        authoredRotation = true;
                        break;
                }

                var weight = TweenMixerUtility.GetClipWeight(playable, i, this.Director, this.ClipStarts, this.ClipEnds);
                if (weight <= 0f)
                {
                    continue;
                }

                var normalized = TweenMixerUtility.GetSampleNormalizedTime(playable, i, input);
                var ease = behaviour.CreateEaseSettings();
                var kind = AnimatedPropertyKindUtil.FromTransformChannel(behaviour.Channel);

                switch (behaviour.Channel)
                {
                    case TransformChannel.Position:
                        {
                            var absolute = ClipValueEvaluator.EvaluateVector3(
                                behaviour.From,
                                behaviour.To,
                                normalized,
                                ease,
                                behaviour.ValueMode,
                                rest.LocalPosition);
                            var contribution = ClipValueEvaluator.ToContributionValue(
                                absolute,
                                rest.LocalPosition,
                                behaviour.BlendMode);
                            buffer.PushVector3(new PropertyKey(targetId, kind), contribution, weight, behaviour.BlendMode);
                            this.touchedPosition = true;
                            break;
                        }

                    case TransformChannel.Scale:
                        {
                            var absolute = ClipValueEvaluator.EvaluateVector3(
                                behaviour.From,
                                behaviour.To,
                                normalized,
                                ease,
                                behaviour.ValueMode,
                                rest.LocalScale);
                            var contribution = ClipValueEvaluator.ToContributionValue(
                                absolute,
                                rest.LocalScale,
                                behaviour.BlendMode);
                            buffer.PushVector3(new PropertyKey(targetId, kind), contribution, weight, behaviour.BlendMode);
                            this.touchedScale = true;
                            break;
                        }

                    case TransformChannel.Rotation:
                        {
                            var absolute = ClipValueEvaluator.EvaluateQuaternion(
                                behaviour.From,
                                behaviour.To,
                                normalized,
                                ease,
                                behaviour.ValueMode,
                                rest.LocalRotation);
                            var contribution = ClipValueEvaluator.ToContributionValue(
                                absolute,
                                rest.LocalRotation,
                                behaviour.BlendMode);
                            buffer.PushQuaternion(new PropertyKey(targetId, kind), contribution, weight, behaviour.BlendMode);
                            this.touchedRotation = true;
                            break;
                        }
                }
            }

            if (authoredPosition)
            {
                TweenMixerUtility.FlushOrRestoreVector3(
                    buffer,
                    new PropertyKey(targetId, AnimatedPropertyKind.TransformLocalPosition),
                    rest.LocalPosition,
                    this.positionProperty,
                    this.touchedPosition);
            }

            if (authoredScale)
            {
                TweenMixerUtility.FlushOrRestoreVector3(
                    buffer,
                    new PropertyKey(targetId, AnimatedPropertyKind.TransformLocalScale),
                    rest.LocalScale,
                    this.scaleProperty,
                    this.touchedScale);
            }

            if (authoredRotation)
            {
                TweenMixerUtility.FlushOrRestoreQuaternion(
                    buffer,
                    new PropertyKey(targetId, AnimatedPropertyKind.TransformLocalRotation),
                    rest.LocalRotation,
                    this.rotationProperty,
                    this.touchedRotation);
            }
        }

        private void EnsureProperties(Transform transform)
        {
            if (this.positionProperty == null)
            {
                this.positionProperty = new LocalPositionProperty(transform);
            }

            if (this.rotationProperty == null)
            {
                this.rotationProperty = new LocalRotationProperty(transform);
            }

            if (this.scaleProperty == null)
            {
                this.scaleProperty = new LocalScaleProperty(transform);
            }
        }
    }
}
