using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public class ExperienceBarView : MonoBehaviour, IExperienceBarView
    {
        [SerializeField]
        private Image fillImage;
        [SerializeField]
        private Image dropTrailImage;
        [SerializeField]
        private Image gainTrailImage;
        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.35f, Ease.OutQuad);
        [SerializeField]
        private TweenSettings dropTrailTweenSettings = new(0.45f, Ease.InOutSine, startDelay: 0.35f);

        public void AnimateTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);

            var fill = this.fillImage.fillAmount;
            var gain = this.gainTrailImage.fillAmount;
            var drop = this.dropTrailImage.fillAmount;

            // Layer order (left → right): fill ≤ gain ≤ drop.
            if (percentage >= fill)
            {
                // Gain, or a drop that only eats the pending gain trail.
                var gainReduction = Mathf.Max(0f, gain - percentage);
                this.gainTrailImage.fillAmount = percentage;
                this.dropTrailImage.fillAmount = Mathf.Max(percentage, drop - gainReduction);

                Tween.UIFillAmount(this.fillImage, percentage, this.fillTweenSettings);

                if (this.dropTrailImage.fillAmount > percentage)
                {
                    Tween.UIFillAmount(this.dropTrailImage, percentage, this.dropTrailTweenSettings);
                }
                else
                {
                    Tween.StopAll(this.dropTrailImage);
                }
            }
            else
            {
                // Drop past the gain trail — reduce fill and show a white trail.
                var whiteWidth = Mathf.Max(0f, drop - gain);
                this.dropTrailImage.fillAmount = fill + whiteWidth;
                this.fillImage.fillAmount = percentage;
                this.gainTrailImage.fillAmount = percentage;

                Tween.StopAll(this.fillImage);
                Tween.StopAll(this.gainTrailImage);
                Tween.UIFillAmount(this.dropTrailImage, percentage, this.dropTrailTweenSettings);
            }
        }

        public void SetTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);

            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.dropTrailImage);
            Tween.StopAll(this.gainTrailImage);

            this.fillImage.fillAmount = percentage;
            this.dropTrailImage.fillAmount = percentage;
            this.gainTrailImage.fillAmount = percentage;
        }

        private void OnDisable()
        {
            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.dropTrailImage);
            Tween.StopAll(this.gainTrailImage);
        }
    }
}
