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
        [SerializeField]
        private float levelUpHoldDuration = 0.2f;

        private bool isPlayingLevelUpSequence;
        private int pendingFullFills;
        private float pendingSettlePercentage;

        public void AnimateTo(float percentage)
        {
            if (this.isPlayingLevelUpSequence)
            {
                return;
            }

            this.AnimateToInternal(percentage);
        }

        public void AnimateLevelUp(float settlePercentage)
        {
            this.pendingSettlePercentage = Mathf.Clamp01(settlePercentage);
            this.pendingFullFills++;

            if (!this.isPlayingLevelUpSequence)
            {
                this.isPlayingLevelUpSequence = true;
                this.PlayNextFullFill();
            }
        }

        public void SetTo(float percentage)
        {
            this.CancelLevelUpSequence();
            this.SnapTo(percentage);
        }

        private void PlayNextFullFill()
        {
            this.AnimateFillToFull(this.OnFullFillComplete);
        }

        private void OnFullFillComplete()
        {
            this.fillImage.fillAmount = 1f;
            this.gainTrailImage.fillAmount = 1f;
            this.dropTrailImage.fillAmount = 1f;

            if (this.levelUpHoldDuration > 0f)
            {
                Tween.Delay(this, this.levelUpHoldDuration, view => view.AdvanceLevelUpSequence());
                return;
            }

            this.AdvanceLevelUpSequence();
        }

        private void AdvanceLevelUpSequence()
        {
            this.pendingFullFills = Mathf.Max(0, this.pendingFullFills - 1);
            this.SnapTo(0f);

            if (this.pendingFullFills > 0)
            {
                this.PlayNextFullFill();
                return;
            }

            this.isPlayingLevelUpSequence = false;
            var settle = this.pendingSettlePercentage;
            if (settle > 0f)
            {
                this.AnimateToInternal(settle);
            }
        }

        private void AnimateToInternal(float percentage)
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

        private void AnimateFillToFull(System.Action onComplete)
        {
            this.gainTrailImage.fillAmount = 1f;
            this.dropTrailImage.fillAmount = Mathf.Max(1f, this.dropTrailImage.fillAmount);

            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.dropTrailImage);

            if (this.fillImage.fillAmount >= 0.999f)
            {
                this.fillImage.fillAmount = 1f;
                onComplete?.Invoke();
                return;
            }

            Tween.UIFillAmount(this.fillImage, 1f, this.fillTweenSettings)
                .OnComplete(this, _ => onComplete?.Invoke());
        }

        private void SnapTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);

            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.dropTrailImage);
            Tween.StopAll(this.gainTrailImage);

            this.fillImage.fillAmount = percentage;
            this.dropTrailImage.fillAmount = percentage;
            this.gainTrailImage.fillAmount = percentage;
        }

        private void CancelLevelUpSequence()
        {
            this.isPlayingLevelUpSequence = false;
            this.pendingFullFills = 0;
            this.pendingSettlePercentage = 0f;
            Tween.StopAll(this);
        }

        private void OnDisable()
        {
            this.CancelLevelUpSequence();
            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.dropTrailImage);
            Tween.StopAll(this.gainTrailImage);
        }
    }
}
