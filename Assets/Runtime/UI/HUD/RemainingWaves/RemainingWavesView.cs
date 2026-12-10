using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingWaves
{
    public sealed class RemainingWavesView : MonoBehaviour, IRemainingWavesView
    {
        public const string Caption = "Waves completed";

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

        private void Awake()
        {
            this.ApplyChrome();
        }

        private void OnDisable()
        {
            if (this.fillImage != null)
            {
                Tween.StopAll(this.fillImage);
            }
        }

        public void Show(int completed, int total, float fill, bool immediate)
        {
            if (this.fractionLabel != null)
            {
                var safeCompleted = Mathf.Max(0, completed);
                var safeTotal = Mathf.Max(0, total);
                this.fractionLabel.text = $"{safeCompleted} / {safeTotal}";
            }

            this.SetVisible(true);
            this.ApplyFill(Mathf.Clamp01(fill), immediate);
        }

        public void Hide()
        {
            if (this.fillImage != null)
            {
                Tween.StopAll(this.fillImage);
            }

            this.SetVisible(false);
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

        private void SetVisible(bool visible)
        {
            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.alpha = visible ? 1f : 0f;
            this.canvasGroup.blocksRaycasts = false;
            this.canvasGroup.interactable = false;
        }

        private void ApplyChrome()
        {
            if (this.captionLabel != null)
            {
                this.captionLabel.text = Caption;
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
