using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    public class GraphicColorTweenMixerBehaviour : PlayableBehaviour
    {
        private GraphicColorProperty colorProperty;
        private bool touched;
        private bool authored;

        public TimelineAnimationSession Session { get; set; }

        public PlayableDirector Director { get; set; }

        public double[] ClipStarts { get; set; }

        public double[] ClipEnds { get; set; }

        public override void OnGraphStart(Playable playable)
        {
            this.Session?.ResetRestPoses();
            this.colorProperty = null;
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            this.Session?.Buffer.BeginFrame(info.frameId);
            this.touched = false;
            this.authored = false;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var graphic = playerData as Graphic;
            if (graphic == null || this.Session == null)
            {
                return;
            }

            if (this.colorProperty == null)
            {
                this.colorProperty = new GraphicColorProperty(graphic);
            }

            var key = new PropertyKey(graphic.GetEntityId(), AnimatedPropertyKind.GraphicColor);
            var rest = this.Session.GetOrCaptureColor(key, graphic.color);
            var buffer = this.Session.Buffer;

            var inputCount = playable.GetInputCount();
            for (var i = 0; i < inputCount; i++)
            {
                var input = playable.GetInput(i);
                if (!input.IsValid())
                {
                    continue;
                }

                var behaviour = TweenMixerUtility.GetBehaviour<GraphicColorTweenBehaviour>(input);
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
                var absolute = ClipValueEvaluator.EvaluateColor(
                    behaviour.From,
                    behaviour.To,
                    normalized,
                    behaviour.CreateEaseSettings(),
                    behaviour.ValueMode,
                    rest);
                var contribution = ClipValueEvaluator.ToContributionValue(absolute, rest, behaviour.BlendMode);
                buffer.PushColor(key, contribution, weight, behaviour.BlendMode);
                this.touched = true;
            }

            if (this.authored)
            {
                TweenMixerUtility.FlushOrRestoreColor(buffer, key, rest, this.colorProperty, this.touched);
            }
        }
    }
}
