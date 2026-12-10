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
        private Tween fillTween;

        public bool IsCelebratingLevelUp => this.isPlayingLevelUpSequence;

        private void Awake()
        {
            this.CacheNormalColors();
        }

        public void ReserveGain(float percentage)
        {
            if (this.isPlayingLevelUpSequence || this.fillImage == null || this.gainTrailImage == null)
            {
                return;
            }

            percentage = Mathf.Clamp01(percentage);
            if (percentage + 0.0001f < this.gainTrailImage.fillAmount)
            {
                return;
            }

            if (percentage < this.fillImage.fillAmount)
            {
                return;
            }

            var gain = this.gainTrailImage.fillAmount;
            var drop = this.dropTrailImage != null ? this.dropTrailImage.fillAmount : percentage;
            var gainReduction = Mathf.Max(0f, gain - percentage);
            this.gainTrailImage.fillAmount = percentage;
            if (this.dropTrailImage != null)
            {
                this.dropTrailImage.fillAmount = Mathf.Max(percentage, drop - gainReduction);
            }
        }

        public void ReleaseFill(float percentage)
        {
            if (this.fillImage == null)
            {
                return;
            }

            percentage = Mathf.Clamp01(percentage);
            if (this.isPlayingLevelUpSequence)
            {
                this.pendingSettlePercentage = percentage;
                return;
            }

            this.PlayFillTween(percentage, this.fillTweenSettings, null);
        }

        public void AnimateTo(float percentage)
        {
            if (this.fillImage == null)
            {
                return;
            }

            if (this.isPlayingLevelUpSequence)
            {
                this.pendingSettlePercentage = Mathf.Clamp01(percentage);
                return;
            }

            percentage = Mathf.Clamp01(percentage);
            if (percentage < this.fillImage.fillAmount)
            {
                this.AnimateDrop(percentage);
                return;
            }

            this.ReserveGain(percentage);
            this.ReleaseFill(percentage);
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
                this.AnimateTo(settle);
            }
        }

        private void AnimateDrop(float percentage)
        {
            var fill = this.fillImage.fillAmount;
            var gain = this.gainTrailImage.fillAmount;
            var drop = this.dropTrailImage.fillAmount;
            var whiteWidth = Mathf.Max(0f, drop - gain);
            this.dropTrailImage.fillAmount = fill + whiteWidth;
            this.fillImage.fillAmount = percentage;
            this.gainTrailImage.fillAmount = percentage;

            this.StopFillTween();
            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.gainTrailImage);
            Tween.UIFillAmount(this.dropTrailImage, percentage, this.dropTrailTweenSettings);
        }

        private void PlayFillTween(float percentage, TweenSettings settings, Action onComplete)
        {
            this.StopFillTween();
            this.fillTween = Tween.UIFillAmount(this.fillImage, percentage, settings);
            if (onComplete == null)
            {
                return;
            }

            this.fillTween = this.fillTween.OnComplete(this, _ => onComplete());
        }

        private void StopFillTween()
        {
            if (this.fillTween.isAlive)
            {
                this.fillTween.Stop();
            }
        }

        private void AnimateFillToFull(System.Action onComplete)
        {
            this.RestoreNormalColors();
            this.gainTrailImage.fillAmount = 1f;
            this.dropTrailImage.fillAmount = Mathf.Max(1f, this.dropTrailImage.fillAmount);

            this.StopFillTween();
            Tween.StopAll(this.dropTrailImage);

            if (this.fillImage.fillAmount >= 0.999f)
            {
                this.fillImage.fillAmount = 1f;
                onComplete?.Invoke();
                return;
            }

            this.PlayFillTween(1f, this.fillTweenSettings, onComplete);
        }

        private void SnapTo(float percentage)
        {
            percentage = Mathf.Clamp01(percentage);
            this.StopFillTween();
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
            this.StopFillTween();
            Tween.StopAll(this.fillImage);
            Tween.StopAll(this.dropTrailImage);
            Tween.StopAll(this.gainTrailImage);
        }
    }
}
