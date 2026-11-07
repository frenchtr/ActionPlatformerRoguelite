using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ManaBar
{
    public class ManaBarView : MonoBehaviour, IManaBarView
    {
        [SerializeField]
        private Image fillImage;
        [SerializeField]
        private Image spendTrailImage;
        [SerializeField]
        private Image restoreTrailImage;
        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.35f, Ease.OutQuad);
        [SerializeField]
        private TweenSettings spendTrailTweenSettings = new(0.45f, Ease.InOutSine, startDelay: 0.35f);

        public void AnimateTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);

            var fill = this.fillImage.fillAmount;
            var restore = this.restoreTrailImage.fillAmount;
            var spend = this.spendTrailImage.fillAmount;

            // Layer order (left → right): fill ≤ restore ≤ spend.
            if (percentage >= fill)
            {
                // Restore, or spend that only eats the pending restore trail.
                var restoreReduction = Mathf.Max(0f, restore - percentage);
                this.restoreTrailImage.fillAmount = percentage;
                this.spendTrailImage.fillAmount = Mathf.Max(percentage, spend - restoreReduction);

                Tween.UIFillAmount(this.fillImage, percentage, this.fillTweenSettings);

                if (this.spendTrailImage.fillAmount > percentage)
                {
                    Tween.UIFillAmount(this.spendTrailImage, percentage, this.spendTrailTweenSettings);
                }
                else
                {
                    Tween.StopAll(this.spendTrailImage);
                }
            }
            else
            {
                // Spend past the restore trail — reduce fill and show a white trail.
                var whiteWidth = Mathf.Max(0f, spend - restore);
                this.spendTrailImage.fillAmount = fill + whiteWidth;
                this.fillImage.fillAmount = percentage;
                this.restoreTrailImage.fillAmount = percentage;

                Tween.StopAll(this.fillImage);
                Tween.StopAll(this.restoreTrailImage);
                Tween.UIFillAmount(this.spendTrailImage, percentage, this.spendTrailTweenSettings);
            }
        }

        public void SetTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);

            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.spendTrailImage);
            Tween.StopAll(this.restoreTrailImage);

            this.fillImage.fillAmount = percentage;
            this.spendTrailImage.fillAmount = percentage;
            this.restoreTrailImage.fillAmount = percentage;
        }

        private void OnDisable()
        {
            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.spendTrailImage);
            Tween.StopAll(this.restoreTrailImage);
        }
    }
}
