using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BloodVignette
{
    public class BloodVignetteView : MonoBehaviour, IBloodVignetteView
    {
        [SerializeField]
        private Image image;

        [SerializeField]
        [Tooltip("How PrimeTween eases the image alpha toward the curve's target.")]
        private TweenSettings alphaTweenSettings = new(0.35f, Ease.OutQuad);

        [SerializeField]
        [Tooltip("Target alpha for a health percent. Horizontal axis is health. Vertical axis is alpha.")]
        private AnimationCurve alphaByHealth = DefaultAlphaByHealth();

        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("How far an In beat lifts alpha toward opaque, as a fraction of the headroom above the health curve. Out fades that lift away.")]
        private float pulseStrength = 0.4f;

        [SerializeField]
        [Tooltip("How PrimeTween eases the heartbeat lift in and back out.")]
        private TweenSettings pulseTweenSettings = new(0.08f, Ease.OutQuad);

        private float baseOpacity;

        private float envelope;

        private Tween baseTween;

        private Tween envelopeTween;

        public void AnimateTo(float percentage)
        {
            if (this.image == null)
            {
                return;
            }

            var opacity = OpacityFor(percentage, this.alphaByHealth);
            this.StopBaseTween();
            this.baseTween = Tween.Custom(
                this,
                this.baseOpacity,
                opacity,
                this.alphaTweenSettings,
                static (target, value) =>
                {
                    target.baseOpacity = value;
                    target.Apply();
                });
        }

        public void SetTo(float percentage)
        {
            if (this.image == null)
            {
                return;
            }

            this.StopBaseTween();
            this.StopEnvelopeTween();
            this.baseOpacity = OpacityFor(percentage, this.alphaByHealth);
            this.envelope = 0f;
            this.Apply();
        }

        public void PulseIn()
        {
            this.TweenEnvelope(1f);
        }

        public void PulseOut()
        {
            this.TweenEnvelope(0f);
        }

        /// <summary>
        /// Clear from full health through half, then linear to opaque at empty.
        /// </summary>
        public static AnimationCurve DefaultAlphaByHealth()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1f, -2f, -2f),
                new Keyframe(0.5f, 0f, -2f, 0f),
                new Keyframe(1f, 0f, 0f, 0f));
        }

        public static float OpacityFor(float percentage, AnimationCurve alphaByHealth)
        {
            if (alphaByHealth == null || alphaByHealth.length == 0)
            {
                return 0f;
            }

            percentage = Mathf.Clamp01(percentage);
            return Mathf.Clamp01(alphaByHealth.Evaluate(percentage));
        }

        /// <summary>
        /// Health-curve alpha plus a beat lift. The lift spends <paramref name="pulseStrength"/> of the
        /// remaining headroom, so a nearly opaque vignette still throbs and a clear one can show the beat.
        /// </summary>
        public static float DisplayAlpha(float baseOpacity, float pulseStrength, float envelope)
        {
            baseOpacity = Mathf.Clamp01(baseOpacity);
            pulseStrength = Mathf.Clamp01(pulseStrength);
            envelope = Mathf.Clamp01(envelope);
            return baseOpacity + ((1f - baseOpacity) * pulseStrength * envelope);
        }

        private void TweenEnvelope(float target)
        {
            if (this.image == null)
            {
                return;
            }

            this.StopEnvelopeTween();
            this.envelopeTween = Tween.Custom(
                this,
                this.envelope,
                target,
                this.pulseTweenSettings,
                static (view, value) =>
                {
                    view.envelope = value;
                    view.Apply();
                });
        }

        private void Apply()
        {
            if (this.image == null)
            {
                return;
            }

            var color = this.image.color;
            color.a = DisplayAlpha(this.baseOpacity, this.pulseStrength, this.envelope);
            this.image.color = color;
        }

        private void StopBaseTween()
        {
            if (this.baseTween.isAlive)
            {
                this.baseTween.Stop();
            }
        }

        private void StopEnvelopeTween()
        {
            if (this.envelopeTween.isAlive)
            {
                this.envelopeTween.Stop();
            }
        }

        private void OnDisable()
        {
            this.StopBaseTween();
            this.StopEnvelopeTween();
        }
    }
}
