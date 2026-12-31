using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.HealthBar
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
        [SerializeField]
        private Image deniedFlashImage;
        [SerializeField]
        private TweenSettings deniedFlashInSettings = new(0.08f, Ease.OutQuad);
        [SerializeField]
        private TweenSettings deniedFlashOutSettings = new(0.08f, Ease.InQuad);
        [SerializeField]
        [Range(0f, 1f)]
        private float minDeniedFlashFill = 0.04f;

        private const int DeniedFlashCount = 3;

        private Sequence deniedFlash;
        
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
            this.StopDeniedFlash();

            this.fillImage.fillAmount = percentage;
            this.damageTrailImage.fillAmount = percentage;
            this.healingTrailImage.fillAmount = percentage;
        }

        public void FlashDenied(float percentage)
        {
            if (this.deniedFlashImage == null)
            {
                return;
            }

            this.StopDeniedFlash();
            this.deniedFlashImage.fillAmount = ResolveDeniedFlashFill(percentage, this.minDeniedFlashFill);
            this.deniedFlashImage.color = new Color(1f, 1f, 1f, 0f);
            var sequence = Sequence.Create();
            for (var i = 0; i < DeniedFlashCount; i++)
            {
                sequence = sequence
                    .Chain(Tween.Alpha(this.deniedFlashImage, 1f, this.deniedFlashInSettings))
                    .Chain(Tween.Alpha(this.deniedFlashImage, 0f, this.deniedFlashOutSettings));
            }

            this.deniedFlash = sequence;
        }

        private void OnDisable()
        {
            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.damageTrailImage);
            Tween.StopAll(this.healingTrailImage);
            this.StopDeniedFlash();
        }

        private void StopDeniedFlash()
        {
            if (this.deniedFlash.isAlive)
            {
                this.deniedFlash.Stop();
            }

            this.deniedFlash = default;

            if (this.deniedFlashImage == null)
            {
                return;
            }

            Tween.StopAll(this.deniedFlashImage);
            var color = this.deniedFlashImage.color;
            color.a = 0f;
            this.deniedFlashImage.color = color;
        }

        private static float ResolveDeniedFlashFill(float percentage, float minimumWhenEmpty)
        {
            percentage = Mathf.Clamp01(percentage);
            if (percentage <= 0f)
            {
                return Mathf.Clamp01(minimumWhenEmpty);
            }

            return percentage;
        }
    }
}
