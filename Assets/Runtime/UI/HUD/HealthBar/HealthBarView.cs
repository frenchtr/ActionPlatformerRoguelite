using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar
{
    public class HealthBarView : MonoBehaviour, IHealthBarView
    {
        [SerializeField]
        private Image fillImage;
        [SerializeField]
        private Image damageTrailImage;
        [SerializeField]
        private Image healingTrailImage;
        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.35f, Ease.OutQuad);
        [SerializeField]
        private TweenSettings damageTrailTweenSettings = new(0.45f, Ease.InOutSine, startDelay: 0.35f);
        
        public void AnimateTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);

            var fill = this.fillImage.fillAmount;
            var healing = this.healingTrailImage.fillAmount;
            var damage = this.damageTrailImage.fillAmount;

            // Layer order (left → right): fill ≤ healing ≤ damage.
            if (percentage >= fill)
            {
                // Heal, or damage that only eats the pending healing trail.
                var healingReduction = Mathf.Max(0f, healing - percentage);
                this.healingTrailImage.fillAmount = percentage;
                this.damageTrailImage.fillAmount = Mathf.Max(percentage, damage - healingReduction);

                Tween.UIFillAmount(this.fillImage, percentage, this.fillTweenSettings);

                if (this.damageTrailImage.fillAmount > percentage)
                {
                    Tween.UIFillAmount(this.damageTrailImage, percentage, this.damageTrailTweenSettings);
                }
                else
                {
                    Tween.StopAll(this.damageTrailImage);
                }
            }
            else
            {
                // Damage past the healing trail — reduce fill and show a white trail.
                var whiteWidth = Mathf.Max(0f, damage - healing);
                this.damageTrailImage.fillAmount = fill + whiteWidth;
                this.fillImage.fillAmount = percentage;
                this.healingTrailImage.fillAmount = percentage;

                Tween.StopAll(this.fillImage);
                Tween.StopAll(this.healingTrailImage);
                Tween.UIFillAmount(this.damageTrailImage, percentage, this.damageTrailTweenSettings);
            }
        }

        public void SetTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);

            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.damageTrailImage);
            Tween.StopAll(this.healingTrailImage);

            this.fillImage.fillAmount = percentage;
            this.damageTrailImage.fillAmount = percentage;
            this.healingTrailImage.fillAmount = percentage;
        }

        private void OnDisable()
        {
            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.damageTrailImage);
            Tween.StopAll(this.healingTrailImage);
        }
    }
}
