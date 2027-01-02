using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips
{
    public sealed class TooltipView : MonoBehaviour, ITooltipView
    {
        private const float PanelWidth = 320f;
        private const float IconSize = 56f;

        private RectTransform root;
        private RectTransform panel;
        private Image icon;
        private Image rarityBar;
        private TMP_Text titleText;
        private TMP_Text rarityText;
        private TMP_Text descriptionText;
        private RectTransform anchor;
        private Canvas canvas;

        public bool IsVisible => this.panel != null && this.panel.gameObject.activeSelf;

        public RectTransform Root => this.root;

        public void Show(TooltipContent content, RectTransform anchor)
        {
            this.EnsureBuilt();
            this.anchor = anchor;
            this.Bind(content);
            this.panel.gameObject.SetActive(true);
            this.Place();
        }

        public void Hide()
        {
            this.anchor = null;
            if (this.panel != null)
            {
                this.panel.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (this.IsVisible)
            {
                this.Place();
            }
        }

        private void Bind(TooltipContent content)
        {
            if (this.icon != null)
            {
                this.icon.sprite = content.Icon;
                this.icon.enabled = content.Icon != null;
            }

            if (this.titleText != null)
            {
                this.titleText.text = content.Title;
            }

            if (this.rarityBar != null)
            {
                this.rarityBar.enabled = content.ShowRarity;
                if (content.ShowRarity)
                {
                    this.rarityBar.color = BoonRarityColors.For(content.Rarity);
                }
            }

            if (this.rarityText != null)
            {
                this.rarityText.gameObject.SetActive(content.ShowSubtitle);
                if (content.ShowRarity)
                {
                    this.rarityText.text = BoonRarityColors.Label(content.Rarity, content.Rank, content.RankCap);
                    this.rarityText.color = BoonRarityColors.For(content.Rarity);
                }
                else
                {
                    this.rarityText.text = content.Subtitle;
                    this.rarityText.color = DialogChromePalette.InkDim;
                }
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.text = content.Description;
                this.descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(content.Description));
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(this.panel);
        }

        private void Place()
        {
            if (this.panel == null || this.root == null || this.anchor == null)
            {
                return;
            }

            this.canvas = this.root.GetComponentInParent<Canvas>();
            var camera = this.canvas != null && this.canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? this.canvas.worldCamera
                : null;
            var corners = new Vector3[4];
            this.anchor.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(this.root, min, camera, out var localMin);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(this.root, max, camera, out var localMax);
            var anchorRect = Rect.MinMaxRect(
                Mathf.Min(localMin.x, localMax.x),
                Mathf.Min(localMin.y, localMax.y),
                Mathf.Max(localMin.x, localMax.x),
                Mathf.Max(localMin.y, localMax.y));
            var canvasRect = this.root.rect;
            var size = this.panel.rect.size;
            if (size.x < 1f || size.y < 1f)
            {
                size = new Vector2(PanelWidth, 160f);
            }

            var placed = TooltipPlacement.Place(canvasRect, anchorRect, size);
            this.panel.anchoredPosition = placed;
        }

        private void EnsureBuilt()
        {
            if (this.panel != null)
            {
                return;
            }

            this.root = (RectTransform)this.transform;
            var panelObject = new GameObject("Panel", typeof(RectTransform));
            this.panel = (RectTransform)panelObject.transform;
            this.panel.SetParent(this.root, false);
            this.panel.anchorMin = new Vector2(0.5f, 0.5f);
            this.panel.anchorMax = new Vector2(0.5f, 0.5f);
            this.panel.pivot = new Vector2(0f, 1f);
            this.panel.sizeDelta = new Vector2(PanelWidth, 0f);

            var background = panelObject.AddComponent<Image>();
            background.color = DialogChromePalette.Panel;
            background.raycastTarget = false;

            var layout = panelObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 12, 12);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = panelObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var header = new GameObject("Header", typeof(RectTransform));
            header.transform.SetParent(this.panel, false);
            var headerLayout = header.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            var headerElement = header.AddComponent<LayoutElement>();
            headerElement.minHeight = IconSize;

            var iconObject = new GameObject("Icon", typeof(RectTransform));
            iconObject.transform.SetParent(header.transform, false);
            this.icon = iconObject.AddComponent<Image>();
            this.icon.preserveAspect = true;
            this.icon.raycastTarget = false;
            var iconElement = iconObject.AddComponent<LayoutElement>();
            iconElement.preferredWidth = IconSize;
            iconElement.preferredHeight = IconSize;
            iconElement.minWidth = IconSize;
            iconElement.minHeight = IconSize;
            iconElement.flexibleWidth = 0f;

            var titles = new GameObject("Titles", typeof(RectTransform));
            titles.transform.SetParent(header.transform, false);
            var titlesLayout = titles.AddComponent<VerticalLayoutGroup>();
            titlesLayout.spacing = 2f;
            titlesLayout.childAlignment = TextAnchor.MiddleLeft;
            titlesLayout.childControlWidth = true;
            titlesLayout.childControlHeight = true;
            titlesLayout.childForceExpandWidth = true;
            titlesLayout.childForceExpandHeight = false;
            var titlesElement = titles.AddComponent<LayoutElement>();
            titlesElement.flexibleWidth = 1f;
            titlesElement.minWidth = 160f;

            this.titleText = CreateText(titles.transform, "Title", UiTypeScale.Caption, DialogChromePalette.Ink, FontStyles.Bold);
            this.titleText.textWrappingMode = TextWrappingModes.Normal;
            this.rarityText = CreateText(titles.transform, "Rarity", UiTypeScale.Chip, DialogChromePalette.InkDim, FontStyles.Normal);

            var barObject = new GameObject("RarityBar", typeof(RectTransform));
            barObject.transform.SetParent(this.panel, false);
            this.rarityBar = barObject.AddComponent<Image>();
            this.rarityBar.raycastTarget = false;
            var barElement = barObject.AddComponent<LayoutElement>();
            barElement.minHeight = 4f;
            barElement.preferredHeight = 4f;

            this.descriptionText = CreateText(
                this.panel,
                "Description",
                UiTypeScale.Chip,
                DialogChromePalette.Ink,
                FontStyles.Normal);
            this.descriptionText.textWrappingMode = TextWrappingModes.Normal;

            this.panel.gameObject.SetActive(false);
        }

        private static TMP_Text CreateText(
            Transform parent,
            string name,
            float size,
            Color color,
            FontStyles style)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }
    }
}
