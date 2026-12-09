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
        private TweenSettings alphaTweenSettings = new(0.35f, Ease.OutQuad);

        [SerializeField]
        [Range(0f, 1f)]
        private float visibleBelow = 0.5f;

        public void AnimateTo(float percentage)
        {
            if (this.image == null)
            {
                return;
            }

            var opacity = OpacityFor(percentage, this.visibleBelow);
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
            color.a = OpacityFor(percentage, this.visibleBelow);
            this.image.color = color;
        }

        public static float OpacityFor(float percentage, float visibleBelow)
        {
            percentage = Mathf.Clamp01(percentage);
            visibleBelow = Mathf.Clamp01(visibleBelow);
            if (visibleBelow <= 0f || percentage >= visibleBelow)
            {
                return 0f;
            }

            return 1f - (percentage / visibleBelow);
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
