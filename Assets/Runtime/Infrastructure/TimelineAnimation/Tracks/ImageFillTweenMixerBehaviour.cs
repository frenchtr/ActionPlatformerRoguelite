using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    public class ImageFillTweenMixerBehaviour : PlayableBehaviour
    {
        private ImageFillAmountProperty fillProperty;
        private bool touched;
        private bool authored;

        public TimelineAnimationSession Session { get; set; }

        public PlayableDirector Director { get; set; }

        public double[] ClipStarts { get; set; }

        public double[] ClipEnds { get; set; }

        public override void OnGraphStart(Playable playable)
        {
            this.Session?.ResetRestPoses();
            this.fillProperty = null;
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            this.Session?.Buffer.BeginFrame(info.frameId);
            this.touched = false;
            this.authored = false;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var image = playerData as Image;
            if (image == null || this.Session == null)
            {
                return;
            }

            if (this.fillProperty == null)
            {
                this.fillProperty = new ImageFillAmountProperty(image);
            }

            var key = new PropertyKey(image.GetEntityId(), AnimatedPropertyKind.ImageFillAmount);
            var rest = this.Session.GetOrCaptureFloat(key, image.fillAmount);
            var buffer = this.Session.Buffer;

            var inputCount = playable.GetInputCount();
            for (var i = 0; i < inputCount; i++)
            {
                var input = playable.GetInput(i);
                if (!input.IsValid())
                {
                    continue;
                }

                var behaviour = TweenMixerUtility.GetBehaviour<ImageFillTweenBehaviour>(input);
                if (behaviour == null)
                {
                    continue;
                }

                this.authored = true;
                var weight = TweenMixerUtility.GetClipWeight(playable, i, this.Director, this.ClipStarts, this.ClipEnds);
                if (weight <= 0f)
                {
                    continue;
                }

                var normalized = TweenMixerUtility.GetSampleNormalizedTime(playable, i, input);
                var absolute = ClipValueEvaluator.EvaluateFloat(
                    behaviour.From,
                    behaviour.To,
                    normalized,
                    behaviour.CreateEaseSettings(),
                    behaviour.ValueMode,
                    rest);
                var contribution = ClipValueEvaluator.ToContributionValue(absolute, rest, behaviour.BlendMode);
                buffer.PushFloat(key, contribution, weight, behaviour.BlendMode);
                this.touched = true;
            }

            if (this.authored)
            {
                TweenMixerUtility.FlushOrRestoreFloat(buffer, key, rest, this.fillProperty, this.touched);
            }
        }
    }
}
