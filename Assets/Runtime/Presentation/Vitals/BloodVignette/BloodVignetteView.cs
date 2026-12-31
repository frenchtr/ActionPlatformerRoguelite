using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.BloodVignette
{
    public class BloodVignetteView : MonoBehaviour, IBloodVignetteView
    {
        [SerializeField]
        private Image image;

        [SerializeField]
        [Tooltip("How PrimeTween eases the In-beat peak when health changes. The peak is the health-curve alpha.")]
        private TweenSettings alphaTweenSettings = new(0.35f, Ease.OutQuad);

        [SerializeField]
        [Tooltip("Peak alpha for a health percent. An In beat fades to this. Horizontal axis is health. Vertical axis is alpha.")]
        private AnimationCurve alphaByHealth = DefaultAlphaByHealth();

        [SerializeField]
        [Tooltip("How PrimeTween eases an In beat up to the health-curve alpha, and an Out beat down from it.")]
        private TweenSettings pulseTweenSettings = new(0.08f, Ease.OutQuad);

        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("How far an Out beat fades down from the In-beat alpha. The In beat is the health-curve alpha. 0 holds that alpha. 1 can fade to clear.")]
        private float outFadeAmount = 0.25f;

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
        /// Envelope 1 is the health-curve alpha. Envelope 0 is that alpha minus <paramref name="outFadeAmount"/>, clamped at clear.
        /// </summary>
        public static float DisplayAlpha(float curveOpacity, float envelope, float outFadeAmount)
        {
            curveOpacity = Mathf.Clamp01(curveOpacity);
            envelope = Mathf.Clamp01(envelope);
            outFadeAmount = Mathf.Clamp01(outFadeAmount);
            var outOpacity = Mathf.Max(0f, curveOpacity - outFadeAmount);
            return Mathf.Lerp(outOpacity, curveOpacity, envelope);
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
            color.a = DisplayAlpha(this.baseOpacity, this.envelope, this.outFadeAmount);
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
