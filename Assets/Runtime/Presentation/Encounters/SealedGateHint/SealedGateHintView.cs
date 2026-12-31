using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.SealedGateHint
{
    public sealed class SealedGateHintView : MonoBehaviour, ISealedGateHintView
    {
        public const string Copy = "Clear the room first";

        public const float PulsePeakScale = 1.06f;

        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private TMP_Text labelText;

        [SerializeField]
        [Range(1f, 1.2f)]
        private float pulseScale = PulsePeakScale;

        [SerializeField]
        private TweenSettings fadeInSettings = new(0.28f, Ease.OutCubic, useUnscaledTime: true);

        [SerializeField]
        private TweenSettings fadeOutSettings = new(0.22f, Ease.InCubic, useUnscaledTime: true);

        [SerializeField]
        private TweenSettings pulseSettings = new(
            0.8f,
            Ease.InOutSine,
            cycles: -1,
            cycleMode: CycleMode.Yoyo,
            useUnscaledTime: true);

        private RectTransform rectTransform;
        private Tween fadeTween;
        private Tween pulseTween;
        private Tween settleTween;
        private bool isShown;

        private void Awake()
        {
            this.EnsureRefs();
            this.ApplyHiddenPose();
        }

        private void OnDisable()
        {
            this.StopMotion();
            this.isShown = false;
            this.ApplyHiddenPose();
        }

        private void OnDestroy()
        {
            this.StopMotion();
        }

        public void Show()
        {
            this.EnsureRefs();
            this.ApplyCopy();
            if (this.isShown)
            {
                return;
            }

            this.isShown = true;
            this.StopMotion();
            if (this.canvasGroup == null)
            {
                return;
            }

            this.fadeTween = Tween.Alpha(this.canvasGroup, 1f, this.fadeInSettings);
            this.StartPulse();
        }

        public void Hide()
        {
            this.EnsureRefs();
            if (!this.isShown && !this.HasLiveMotion())
            {
                this.ApplyHiddenPose();
                return;
            }

            this.isShown = false;
            this.StopMotion();
            if (this.rectTransform != null && this.rectTransform.localScale != Vector3.one)
            {
                this.settleTween = Tween.Scale(this.rectTransform, Vector3.one, this.fadeOutSettings);
            }
            else if (this.rectTransform != null)
            {
                this.rectTransform.localScale = Vector3.one;
            }

            if (this.canvasGroup == null)
            {
                return;
            }

            if (this.canvasGroup.alpha > 0f)
            {
                this.fadeTween = Tween.Alpha(this.canvasGroup, 0f, this.fadeOutSettings);
            }
            else
            {
                this.canvasGroup.alpha = 0f;
            }
        }

        private void EnsureRefs()
        {
            if (this.rectTransform == null)
            {
                this.rectTransform = (RectTransform)this.transform;
            }

            if (this.canvasGroup == null)
            {
                this.canvasGroup = this.GetComponent<CanvasGroup>();
            }

            if (this.labelText == null)
            {
                this.labelText = this.GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void ApplyCopy()
        {
            if (this.labelText == null)
            {
                return;
            }

            this.labelText.text = Copy;
            this.labelText.color = DialogChromePalette.Ink;
        }

        private void StartPulse()
        {
            if (this.rectTransform == null)
            {
                return;
            }

            this.rectTransform.localScale = Vector3.one;
            var peak = Mathf.Max(1f, this.pulseScale);
            if (peak <= 1f)
            {
                return;
            }

            this.pulseTween = Tween.Scale(
                this.rectTransform,
                Vector3.one,
                Vector3.one * peak,
                this.pulseSettings);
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
                this.rectTransform.localScale = Vector3.one;
            }
        }

        private bool HasLiveMotion()
        {
            return this.fadeTween.isAlive || this.pulseTween.isAlive || this.settleTween.isAlive;
        }

        private void StopMotion()
        {
            if (this.fadeTween.isAlive)
            {
                this.fadeTween.Stop();
            }

            if (this.pulseTween.isAlive)
            {
                this.pulseTween.Stop();
            }

            if (this.settleTween.isAlive)
            {
                this.settleTween.Stop();
            }

            this.fadeTween = default;
            this.pulseTween = default;
            this.settleTween = default;
        }
    }
}
