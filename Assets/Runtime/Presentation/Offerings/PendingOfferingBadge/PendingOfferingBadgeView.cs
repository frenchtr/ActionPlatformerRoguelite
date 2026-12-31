using System;
using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge
{
    public class PendingOfferingBadgeView : MonoBehaviour, IPendingOfferingBadgeView
    {
        [SerializeField]
        private CanvasGroup canvasGroup;
        [SerializeField]
        private Button button;
        [SerializeField]
        private TMP_Text countLabel;

        [SerializeField]
        private TMP_Text bindingLabel;

        [SerializeField]
        private GameObject bindingRoot;

        [SerializeField]
        private float pulseDuration = 0.65f;

        [SerializeField]
        private float pulseScale = 1.06f;

        public event Action Clicked;

        private bool clickHooked;

        private bool pending;

        private DialogOptionChrome chrome;

        private Sequence attentionPulse;

        private void Awake()
        {
            this.HookClick();
            this.SetPendingCount(0);
        }

        private void OnEnable()
        {
            this.HookClick();
            if (!this.pending)
            {
                this.StopAttentionPulse();
                return;
            }

            this.ResolveChrome()?.SetAttention(true);
            this.PlayAttentionPulse();
        }

        private void OnDisable()
        {
            this.StopAttentionPulse();
        }

        private void OnDestroy()
        {
            this.UnhookClick();
        }

        private void HookClick()
        {
            if (this.clickHooked || this.button == null)
            {
                return;
            }

            this.button.onClick.AddListener(this.OnClicked);
            this.clickHooked = true;
        }

        private void UnhookClick()
        {
            if (!this.clickHooked || this.button == null)
            {
                return;
            }

            this.button.onClick.RemoveListener(this.OnClicked);
            this.clickHooked = false;
        }

        public void SetPendingCount(int count)
        {
            var visible = count > 0;

            if (this.canvasGroup != null)
            {
                this.canvasGroup.alpha = visible ? 1f : 0f;
                this.canvasGroup.blocksRaycasts = visible;
                this.canvasGroup.interactable = visible;
            }

            if (this.countLabel != null)
            {
                this.countLabel.text = count > 99 ? "99+" : Mathf.Max(0, count).ToString();
            }

            if (this.button != null)
            {
                this.button.interactable = visible;
            }

            this.pending = visible;
            this.ResolveChrome()?.SetAttention(visible);
            if (visible && this.isActiveAndEnabled)
            {
                this.PlayAttentionPulse();
                return;
            }

            this.StopAttentionPulse();
        }

        public void SetBindingPrompt(string prompt)
        {
            var visible = !string.IsNullOrEmpty(prompt);
            if (this.bindingLabel != null && visible)
            {
                this.bindingLabel.text = prompt;
            }

            if (this.bindingRoot != null)
            {
                this.bindingRoot.SetActive(visible);
                return;
            }

            if (this.bindingLabel != null)
            {
                this.bindingLabel.gameObject.SetActive(visible);
            }
        }

        private void OnClicked()
        {
            this.Clicked?.Invoke();
        }

        private DialogOptionChrome ResolveChrome()
        {
            if (this.chrome == null)
            {
                this.chrome = this.GetComponent<DialogOptionChrome>();
            }

            return this.chrome;
        }

        private void PlayAttentionPulse()
        {
            if (this.attentionPulse.isAlive)
            {
                return;
            }

            this.AnchorPulseToCenter();
            this.transform.localScale = Vector3.one;
            var chromeNow = this.ResolveChrome();
            chromeNow?.Refresh();

            var settings = new TweenSettings(this.pulseDuration, Ease.InOutSine);
            var highlight = Color.Lerp(DialogChromePalette.Ember, Color.white, 0.4f);
            var sequence = Sequence.Create(cycles: -1, cycleMode: CycleMode.Yoyo)
                .Group(Tween.Scale(this.transform, Vector3.one * this.pulseScale, settings));
            sequence = this.GroupColor(sequence, chromeNow?.StrokeImage, highlight, settings);
            sequence = this.GroupColor(sequence, chromeNow?.AccentImage, highlight, settings);
            sequence = this.GroupColor(sequence, chromeNow?.ChipImage, highlight, settings);
            this.attentionPulse = sequence;
        }

        private Sequence GroupColor(Sequence sequence, Graphic target, Color highlight, TweenSettings settings)
        {
            if (target == null)
            {
                return sequence;
            }

            return sequence.Group(Tween.Color(target, highlight, settings));
        }

        private void AnchorPulseToCenter()
        {
            if (this.transform is not RectTransform rect)
            {
                return;
            }

            var center = new Vector2(0.5f, 0.5f);
            var pivot = rect.pivot;
            if (pivot == center)
            {
                return;
            }

            var size = rect.anchorMin == rect.anchorMax ? rect.sizeDelta : rect.rect.size;
            rect.pivot = center;
            rect.anchoredPosition += new Vector2((center.x - pivot.x) * size.x, (center.y - pivot.y) * size.y);
        }

        private void StopAttentionPulse()
        {
            if (this.attentionPulse.isAlive)
            {
                this.attentionPulse.Stop();
            }

            this.transform.localScale = Vector3.one;
            this.ResolveChrome()?.Refresh();
        }
    }
}
