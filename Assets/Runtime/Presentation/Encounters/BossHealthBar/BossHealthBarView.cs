using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.HealthBar;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossHealthBar
{
    public class BossHealthBarView : HealthBarView, IBossHealthBarView
    {
        private static readonly Vector3 HiddenScale = new(0.92f, 0.92f, 1f);

        [SerializeField]
        private TMP_Text nameLabel;
        [SerializeField]
        private CanvasGroup canvasGroup;
        [SerializeField]
        private TweenSettings showTweenSettings = new(0.6f, Ease.OutCubic);
        [SerializeField]
        private TweenSettings nameRevealTweenSettings = new(0.45f, Ease.OutQuad, startDelay: 0.25f);
        [SerializeField]
        private TweenSettings hideTweenSettings = new(0.35f, Ease.InCubic);
        [SerializeField]
        private float slideOffset = 56f;

        private RectTransform rectTransform;
        private Vector2 restPosition;
        private Sequence transition;
        private bool isVisible;

        public void SetName(string bossName)
        {
            if (this.nameLabel != null)
            {
                this.nameLabel.text = bossName ?? string.Empty;
            }
        }

        public void Show(bool visible)
        {
            if (this.canvasGroup == null || this.isVisible == visible)
            {
                return;
            }

            this.isVisible = visible;
            this.canvasGroup.interactable = visible;
            this.canvasGroup.blocksRaycasts = visible;
            this.transition.Stop();

            this.transition = visible ? this.PlayShow() : this.PlayHide();
        }

        private void Awake()
        {
            this.rectTransform = (RectTransform)this.transform;
            this.restPosition = this.rectTransform.anchoredPosition;

            if (this.canvasGroup == null)
            {
                this.canvasGroup = this.GetComponent<CanvasGroup>();
            }

            this.ApplyHiddenPose();
        }

        private void OnDestroy()
        {
            this.transition.Stop();
        }

        private void ApplyHiddenPose()
        {
            this.canvasGroup.alpha = 0f;
            this.canvasGroup.interactable = false;
            this.canvasGroup.blocksRaycasts = false;
            this.rectTransform.anchoredPosition = this.restPosition + Vector2.up * this.slideOffset;
            this.rectTransform.localScale = HiddenScale;
            this.SetNameAlpha(0f);
        }

        private Sequence PlayShow()
        {
            return Sequence.Create()
                .Group(Tween.Alpha(this.canvasGroup, 1f, this.showTweenSettings))
                .Group(Tween.UIAnchoredPosition(this.rectTransform, this.restPosition, this.showTweenSettings))
                .Group(Tween.Scale(this.rectTransform, Vector3.one, this.showTweenSettings))
                .Group(Tween.Alpha(this.nameLabel, 1f, this.nameRevealTweenSettings));
        }

        private Sequence PlayHide()
        {
            var hiddenPosition = this.restPosition + Vector2.up * (this.slideOffset * 0.5f);

            return Sequence.Create()
                .Group(Tween.Alpha(this.canvasGroup, 0f, this.hideTweenSettings))
                .Group(Tween.UIAnchoredPosition(this.rectTransform, hiddenPosition, this.hideTweenSettings))
                .Group(Tween.Scale(this.rectTransform, HiddenScale, this.hideTweenSettings));
        }

        private void SetNameAlpha(float alpha)
        {
            if (this.nameLabel == null)
            {
                return;
            }

            var color = this.nameLabel.color;
            color.a = alpha;
            this.nameLabel.color = color;
        }
    }
}
