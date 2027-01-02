using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.CardTooltips
{
    /// <summary>
    /// Side panel that shows every tooltip for the selected card at once.
    /// Back or Cancel closes the panel.
    /// </summary>
    public sealed class CardTooltipPanel : MonoBehaviour
    {
        private RectTransform root;
        private TMP_Text body;
        private Button closeButton;
        private bool visible;

        public bool IsVisible => this.visible;

        public static CardTooltipPanel Ensure(Transform parent)
        {
            if (parent == null)
            {
                return null;
            }

            var existing = parent.GetComponentInChildren<CardTooltipPanel>(true);
            if (existing != null)
            {
                existing.BuildIfNeeded();
                return existing;
            }

            var host = new GameObject("CardTooltipPanel", typeof(RectTransform));
            host.transform.SetParent(parent, false);
            var panel = host.AddComponent<CardTooltipPanel>();
            panel.BuildIfNeeded();
            panel.Hide();
            return panel;
        }

        public void Show(string text)
        {
            this.BuildIfNeeded();
            if (this.body != null)
            {
                this.body.text = text ?? string.Empty;
            }

            if (this.root != null)
            {
                this.root.gameObject.SetActive(true);
            }

            this.visible = true;
        }

        public void Hide()
        {
            if (this.root != null)
            {
                this.root.gameObject.SetActive(false);
            }

            this.visible = false;
        }

        public bool TryClose()
        {
            if (!this.visible)
            {
                return false;
            }

            this.Hide();
            return true;
        }

        private void BuildIfNeeded()
        {
            if (this.root != null)
            {
                return;
            }

            this.root = this.transform as RectTransform ?? this.gameObject.AddComponent<RectTransform>();
            this.root.anchorMin = new Vector2(1f, 0.1f);
            this.root.anchorMax = new Vector2(1f, 0.9f);
            this.root.pivot = new Vector2(1f, 0.5f);
            this.root.sizeDelta = new Vector2(360f, 0f);
            this.root.anchoredPosition = new Vector2(-24f, 0f);

            var image = this.gameObject.GetComponent<Image>() ?? this.gameObject.AddComponent<Image>();
            image.color = new Color(0.08f, 0.08f, 0.1f, 0.92f);
            image.raycastTarget = true;

            var textObject = new GameObject("Body", typeof(RectTransform));
            var textRect = (RectTransform)textObject.transform;
            textRect.SetParent(this.root, false);
            textRect.anchorMin = new Vector2(0f, 0.12f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(16f, 8f);
            textRect.offsetMax = new Vector2(-16f, -16f);
            this.body = textObject.AddComponent<TextMeshProUGUI>();
            this.body.fontSize = 20f;
            this.body.richText = true;
            this.body.alignment = TextAlignmentOptions.TopLeft;
            this.body.color = Color.white;
            this.body.raycastTarget = false;

            var closeObject = new GameObject("Back", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var closeRect = (RectTransform)closeObject.transform;
            closeRect.SetParent(this.root, false);
            closeRect.anchorMin = new Vector2(0.1f, 0.02f);
            closeRect.anchorMax = new Vector2(0.9f, 0.1f);
            closeRect.offsetMin = Vector2.zero;
            closeRect.offsetMax = Vector2.zero;
            closeObject.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.24f, 1f);
            this.closeButton = closeObject.GetComponent<Button>();
            this.closeButton.onClick.AddListener(this.Hide);

            var closeLabelObject = new GameObject("Label", typeof(RectTransform));
            var closeLabelRect = (RectTransform)closeLabelObject.transform;
            closeLabelRect.SetParent(closeRect, false);
            closeLabelRect.anchorMin = Vector2.zero;
            closeLabelRect.anchorMax = Vector2.one;
            closeLabelRect.offsetMin = Vector2.zero;
            closeLabelRect.offsetMax = Vector2.zero;
            var closeLabel = closeLabelObject.AddComponent<TextMeshProUGUI>();
            closeLabel.text = "Back";
            closeLabel.alignment = TextAlignmentOptions.Center;
            closeLabel.fontSize = 18f;
            closeLabel.raycastTarget = false;
        }
    }
}
