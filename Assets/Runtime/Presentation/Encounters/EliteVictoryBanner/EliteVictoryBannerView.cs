using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.EliteVictoryBanner
{
    public sealed class EliteVictoryBannerView : MonoBehaviour, IEliteVictoryBannerView
    {
        private static readonly Vector3 HiddenScale = new(0.92f, 0.92f, 1f);

        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private TMP_Text labelText;

        [SerializeField]
        private Graphic accentLine;

        [SerializeField]
        private string victoryLabel = "VICTORY";

        [SerializeField]
        private TweenSettings showTweenSettings = new(0.35f, Ease.OutCubic);

        [SerializeField]
        private TweenSettings hideTweenSettings = new(0.25f, Ease.InCubic);

        [SerializeField]
        [Min(0f)]
        private float holdDuration = 0.9f;

        [SerializeField]
        private float slideOffset = 24f;

        private RectTransform rectTransform;
        private Vector2 restPosition;
        private Sequence transition;
        private Action onFinished;
        private bool isPlaying;

        public bool IsPlaying => this.isPlaying;

        public void Play(Action onFinished)
        {
            if (this.canvasGroup == null || this.rectTransform == null)
            {
                onFinished?.Invoke();
                return;
            }

            if (this.labelText != null)
            {
                this.labelText.text = this.victoryLabel ?? string.Empty;
            }

            this.onFinished = onFinished;
            this.isPlaying = true;
            this.canvasGroup.blocksRaycasts = false;
            this.canvasGroup.interactable = false;
            this.StopTransition();
            this.ApplyHiddenPose();

            // Unscaled so a pause opened during the beat cannot freeze the banner
            // and leave the east exit sealed.
            this.showTweenSettings.useUnscaledTime = true;
            this.hideTweenSettings.useUnscaledTime = true;

            var outPosition = this.restPosition + Vector2.up * (this.slideOffset * 0.5f);

            this.transition = Sequence.Create(useUnscaledTime: true)
                .Group(Tween.Alpha(this.canvasGroup, 1f, this.showTweenSettings))
                .Group(Tween.Scale(this.rectTransform, Vector3.one, this.showTweenSettings))
                .Group(Tween.UIAnchoredPosition(this.rectTransform, this.restPosition, this.showTweenSettings))
                .ChainDelay(this.holdDuration)
                .Chain(
                    Sequence.Create()
                        .Group(Tween.Alpha(this.canvasGroup, 0f, this.hideTweenSettings))
                        .Group(Tween.Scale(this.rectTransform, HiddenScale, this.hideTweenSettings))
                        .Group(Tween.UIAnchoredPosition(this.rectTransform, outPosition, this.hideTweenSettings)))
                .OnComplete(this, view => view.Finish());
        }

        public void Reset()
        {
            this.StopTransition();
            this.isPlaying = false;
            this.onFinished = null;
            this.ApplyHiddenPose();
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

        private void OnDisable()
        {
            this.Reset();
        }

        private void OnDestroy()
        {
            this.StopTransition();
        }

        private void Finish()
        {
            this.isPlaying = false;
            this.ApplyHiddenPose();
            var finished = this.onFinished;
            this.onFinished = null;
            finished?.Invoke();
        }

        private void StopTransition()
        {
            if (this.transition.isAlive)
            {
                this.transition.Stop();
            }

            this.transition = default;
        }

        private void ApplyHiddenPose()
        {
            if (this.canvasGroup != null)
            {
                this.canvasGroup.alpha = 0f;
                this.canvasGroup.interactable = false;
                this.canvasGroup.blocksRaycasts = false;
            }

            if (this.rectTransform != null)
            {
                this.rectTransform.anchoredPosition = this.restPosition + Vector2.up * this.slideOffset;
                this.rectTransform.localScale = HiddenScale;
            }

            if (this.accentLine != null)
            {
                var color = this.accentLine.color;
                color.a = 0.55f;
                this.accentLine.color = color;
            }
        }
    }
}
