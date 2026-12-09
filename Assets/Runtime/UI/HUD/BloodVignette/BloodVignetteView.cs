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

        public void AnimateTo(float percentage)
        {
            if (this.image == null)
            {
                return;
            }

            var opacity = OpacityFor(percentage, this.alphaByHealth);
            Tween.StopAll(this.image);
            Tween.Alpha(this.image, opacity, this.alphaTweenSettings);
        }

        public void SetTo(float percentage)
        {
            if (this.image == null)
            {
                return;
            }

            Tween.StopAll(this.image);
            var color = this.image.color;
            color.a = OpacityFor(percentage, this.alphaByHealth);
            this.image.color = color;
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

        private void OnDisable()
        {
            if (this.image == null)
            {
                return;
            }

            Tween.StopAll(this.image);
        }
    }
}
