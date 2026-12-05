using System;
using PrimeTween;
using TMPro;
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
        private TMP_Text levelLabel;
        [SerializeField]
        private GameObject pendingOfferingBadge;
        [SerializeField]
        private CanvasGroup pendingOfferingBadgeGroup;
        [SerializeField]
        private Button pendingOfferingButton;
        [SerializeField]
        private TMP_Text pendingOfferingCountLabel;
        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.35f, Ease.OutQuad);
        [SerializeField]
        private TweenSettings dropTrailTweenSettings = new(0.45f, Ease.InOutSine, startDelay: 0.35f);
        [SerializeField]
        private Color celebrationColor = new(1f, 0.84f, 0.2f, 1f);
        [SerializeField]
        private Color celebrationFlashColor = Color.white;
        [SerializeField]
        private float levelUpPulseDuration = 0.1f;
        [SerializeField]
        private int levelUpPulseCycles = 4;

        private Color normalFillColor;
        private Color normalGainColor;
        private bool hasCachedNormalColors;
        private bool isPlayingLevelUpSequence;
        private int pendingFullFills;
        private float pendingSettlePercentage;

        public event Action PendingOfferingsClicked;

        private void Awake()
        {
            this.CacheNormalColors();
            if (this.pendingOfferingButton != null)
            {
                this.pendingOfferingButton.onClick.AddListener(this.OnPendingOfferingsClicked);
            }

            this.SetPendingOfferingCount(0);
        }

        private void OnDestroy()
        {
            if (this.pendingOfferingButton != null)
            {
                this.pendingOfferingButton.onClick.RemoveListener(this.OnPendingOfferingsClicked);
            }
        }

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

        public void SetLevel(int level)
        {
            if (this.levelLabel == null)
            {
                return;
            }

            this.levelLabel.text = $"Lv {Mathf.Max(1, level)}";
        }

        public void SetPendingOfferingCount(int count)
        {
            var visible = count > 0;

            // Keep the badge GameObject active so it stays visible in the hierarchy;
            // hide with CanvasGroup when there is nothing pending.
            if (this.pendingOfferingBadge != null && !this.pendingOfferingBadge.activeSelf)
            {
                this.pendingOfferingBadge.SetActive(true);
            }

            if (this.pendingOfferingBadgeGroup != null)
            {
                this.pendingOfferingBadgeGroup.alpha = visible ? 1f : 0f;
                this.pendingOfferingBadgeGroup.blocksRaycasts = visible;
                this.pendingOfferingBadgeGroup.interactable = visible;
            }
            else if (this.pendingOfferingBadge != null)
            {
                this.pendingOfferingBadge.SetActive(visible);
            }

            if (this.pendingOfferingCountLabel != null)
            {
                this.pendingOfferingCountLabel.text = count > 99 ? "99+" : Mathf.Max(0, count).ToString();
            }

            if (this.pendingOfferingButton != null)
            {
                this.pendingOfferingButton.interactable = visible;
            }
        }

        private void OnPendingOfferingsClicked()
        {
            this.PendingOfferingsClicked?.Invoke();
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
            this.PlayLevelUpFlash(this.AdvanceLevelUpSequence);
        }

        private void PlayLevelUpFlash(System.Action onComplete)
        {
            this.CacheNormalColors();

            this.fillImage.color = this.celebrationFlashColor;
            this.gainTrailImage.color = this.celebrationFlashColor;

            var pulseSettings = new TweenSettings(
                this.levelUpPulseDuration,
                Ease.InOutSine,
                cycles: Mathf.Max(1, this.levelUpPulseCycles),
                cycleMode: CycleMode.Yoyo);

            Tween.Color(this.gainTrailImage, this.celebrationFlashColor, this.celebrationColor, pulseSettings);
            Tween.Color(this.fillImage, this.celebrationFlashColor, this.celebrationColor, pulseSettings)
                .OnComplete(this, view =>
                {
                    view.RestoreNormalColors();
                    onComplete?.Invoke();
                });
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
            this.RestoreNormalColors();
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
            this.RestoreNormalColors();

            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.dropTrailImage);
            Tween.StopAll(this.gainTrailImage);

            this.fillImage.fillAmount = percentage;
            this.dropTrailImage.fillAmount = percentage;
            this.gainTrailImage.fillAmount = percentage;
        }

        private void CacheNormalColors()
        {
            if (this.hasCachedNormalColors || this.fillImage == null || this.gainTrailImage == null)
            {
                return;
            }

            // Capture whatever the prefab/designer set as the resting XP colors.
            this.normalFillColor = this.fillImage.color;
            this.normalGainColor = this.gainTrailImage.color;
            this.hasCachedNormalColors = true;
        }

        private void RestoreNormalColors()
        {
            if (this.fillImage != null)
            {
                Tween.StopAll(this.fillImage);
                this.fillImage.color = this.normalFillColor;
            }

            if (this.gainTrailImage != null)
            {
                Tween.StopAll(this.gainTrailImage);
                this.gainTrailImage.color = this.normalGainColor;
            }
        }

        private void CancelLevelUpSequence()
        {
            this.isPlayingLevelUpSequence = false;
            this.pendingFullFills = 0;
            this.pendingSettlePercentage = 0f;
            Tween.StopAll(this);
            this.RestoreNormalColors();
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
