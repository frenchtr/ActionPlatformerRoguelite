using TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Binding;
using UnityEngine;
using UnityEngine.Playables;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Tracks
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

            var rest = this.Session.GetOrCaptureRest(transform);
            var buffer = this.Session.Buffer;
            var targetId = transform.GetInstanceID();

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

                var behaviour = GetBehaviour(input);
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

                var weight = playable.GetInputWeight(i);
                if (weight <= 0f)
                {
                    continue;
                }

                var duration = input.GetDuration();
                var normalized = duration > 0.0 ? (float)(input.GetTime() / duration) : 0f;
                normalized = Mathf.Clamp01(normalized);
                var ease = behaviour.CreateEaseSettings();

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
                        buffer.PushVector3(
                            new PropertyKey(targetId, TransformChannel.Position),
                            contribution,
                            weight,
                            behaviour.BlendMode);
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
                        buffer.PushVector3(
                            new PropertyKey(targetId, TransformChannel.Scale),
                            contribution,
                            weight,
                            behaviour.BlendMode);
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
                        buffer.PushQuaternion(
                            new PropertyKey(targetId, TransformChannel.Rotation),
                            contribution,
                            weight,
                            behaviour.BlendMode);
                        this.touchedRotation = true;
                        break;
                    }
                }
            }

            if (authoredPosition)
            {
                this.FlushOrRestoreVector3(
                    buffer,
                    new PropertyKey(targetId, TransformChannel.Position),
                    rest.LocalPosition,
                    this.positionProperty,
                    this.touchedPosition);
            }

            if (authoredScale)
            {
                this.FlushOrRestoreVector3(
                    buffer,
                    new PropertyKey(targetId, TransformChannel.Scale),
                    rest.LocalScale,
                    this.scaleProperty,
                    this.touchedScale);
            }

            if (authoredRotation)
            {
                this.FlushOrRestoreQuaternion(
                    buffer,
                    new PropertyKey(targetId, TransformChannel.Rotation),
                    rest.LocalRotation,
                    this.rotationProperty,
                    this.touchedRotation);
            }
        }

        private void FlushOrRestoreVector3(
            AnimationContributionBuffer buffer,
            PropertyKey key,
            Vector3 rest,
            IAnimatedProperty<Vector3> property,
            bool touched)
        {
            if (touched)
            {
                buffer.FlushVector3(key, rest, property);
                return;
            }

            if (!buffer.HasVector3Contributions(key))
            {
                property.Write(rest);
            }
        }

        private void FlushOrRestoreQuaternion(
            AnimationContributionBuffer buffer,
            PropertyKey key,
            Quaternion rest,
            IAnimatedProperty<Quaternion> property,
            bool touched)
        {
            if (touched)
            {
                buffer.FlushQuaternion(key, rest, property);
                return;
            }

            if (!buffer.HasQuaternionContributions(key))
            {
                property.Write(rest);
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

        private static TransformTweenBehaviour GetBehaviour(Playable input)
        {
            if (input.GetPlayableType() != typeof(TransformTweenBehaviour))
            {
                return null;
            }

            var scriptPlayable = (ScriptPlayable<TransformTweenBehaviour>)input;
            return scriptPlayable.GetBehaviour();
        }
    }
}
