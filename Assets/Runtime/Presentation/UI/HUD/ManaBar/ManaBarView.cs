using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ManaBar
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
            this.StopDeniedFlash();

            this.fillImage.fillAmount = percentage;
            this.spendTrailImage.fillAmount = percentage;
            this.restoreTrailImage.fillAmount = percentage;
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
            Tween.StopAll(this.spendTrailImage);
            Tween.StopAll(this.restoreTrailImage);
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
