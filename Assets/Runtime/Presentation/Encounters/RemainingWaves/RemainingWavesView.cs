using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingWaves
{
    public sealed class RemainingWavesView : MonoBehaviour, IRemainingWavesView
    {
        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private TMP_Text captionLabel;

        [SerializeField]
        private TMP_Text fractionLabel;

        [SerializeField]
        private Image trackImage;

        [SerializeField]
        private Image fillImage;

        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.25f, Ease.OutQuad);

        [SerializeField]
        private TweenSettings showTweenSettings = new(0.35f, Ease.OutQuad);

        [SerializeField]
        private TweenSettings hideTweenSettings = new(0.35f, Ease.InQuad);

        [SerializeField]
        private TweenSettings clearFadeTweenSettings = new(2f, Ease.InOutQuad);

        [SerializeField]
        [Min(0f)]
        private float clearHoldDuration = 3f;

        private Sequence visibility;
        private Tween showTween;
        private bool dismissArmed;

        private void Awake()
        {
            this.ApplyChrome();
        }

        private void OnDisable()
        {
            this.StopMotion();
            this.dismissArmed = false;
            this.SetHidden();
        }

        public void Show(int completed, int total, float fill, bool immediate)
        {
            if (this.fractionLabel != null)
            {
                var safeCompleted = Mathf.Max(0, completed);
                var safeTotal = Mathf.Max(0, total);
                this.fractionLabel.text = $"{safeCompleted} / {safeTotal}";
            }

            this.ApplyFill(Mathf.Clamp01(fill), immediate);
            if (!this.ShouldFadeIn(immediate))
            {
                return;
            }

            this.FadeIn();
        }

        public void Dismiss()
        {
            if (this.dismissArmed || this.canvasGroup == null)
            {
                return;
            }

            this.dismissArmed = true;
            this.visibility = Sequence.Create()
                .ChainDelay(this.clearHoldDuration)
                .Chain(Tween.Alpha(this.canvasGroup, 0f, this.clearFadeTweenSettings))
                .OnComplete(this, view => view.dismissArmed = false);
        }

        public void Hide()
        {
            this.dismissArmed = false;
            this.StopMotion();
            if (this.fillImage != null)
            {
                Tween.StopAll(this.fillImage);
            }

            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.blocksRaycasts = false;
            this.canvasGroup.interactable = false;
            if (this.canvasGroup.alpha <= 0.001f)
            {
                this.SetHidden();
                return;
            }

            this.visibility = Sequence.Create()
                .Chain(Tween.Alpha(this.canvasGroup, 0f, this.hideTweenSettings));
        }

        private void ApplyFill(float fill, bool immediate)
        {
            if (this.fillImage == null)
            {
                return;
            }

            if (immediate)
            {
                Tween.StopAll(this.fillImage);
                this.fillImage.fillAmount = fill;
                return;
            }

            Tween.UIFillAmount(this.fillImage, fill, this.fillTweenSettings);
        }

        private bool ShouldFadeIn(bool immediate)
        {
            if (immediate)
            {
                return true;
            }

            if (this.canvasGroup == null || this.showTween.isAlive)
            {
                return false;
            }

            return this.canvasGroup.alpha < 0.999f;
        }

        private void FadeIn()
        {
            this.dismissArmed = false;
            this.StopMotion();
            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.blocksRaycasts = false;
            this.canvasGroup.interactable = false;
            if (this.canvasGroup.alpha >= 0.999f)
            {
                return;
            }

            this.showTween = Tween.Alpha(this.canvasGroup, 1f, this.showTweenSettings);
        }

        private void StopMotion()
        {
            if (this.visibility.isAlive)
            {
                this.visibility.Stop();
            }

            this.visibility = default;
            if (this.showTween.isAlive)
            {
                this.showTween.Stop();
            }

            this.showTween = default;
            if (this.canvasGroup != null)
            {
                Tween.StopAll(this.canvasGroup);
            }
        }

        private void SetHidden()
        {
            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.alpha = 0f;
            this.canvasGroup.blocksRaycasts = false;
            this.canvasGroup.interactable = false;
        }

        private void ApplyChrome()
        {
            if (this.captionLabel != null)
            {
                this.captionLabel.fontSize = UiTypeScale.Caption;
                this.captionLabel.color = DialogChromePalette.Ink;
                this.captionLabel.alignment = TextAlignmentOptions.MidlineLeft;
                this.captionLabel.raycastTarget = false;
            }

            if (this.fractionLabel != null)
            {
                this.fractionLabel.fontSize = UiTypeScale.Readout;
                this.fractionLabel.color = DialogChromePalette.Ink;
                this.fractionLabel.raycastTarget = false;
            }

            if (this.trackImage != null)
            {
                this.trackImage.color = DialogChromePalette.Panel;
                this.trackImage.raycastTarget = false;
            }

            if (this.fillImage != null)
            {
                this.fillImage.color = DialogChromePalette.Ember;
                this.fillImage.raycastTarget = false;
                this.fillImage.type = Image.Type.Filled;
                this.fillImage.fillMethod = Image.FillMethod.Horizontal;
            }
        }
    }
}
