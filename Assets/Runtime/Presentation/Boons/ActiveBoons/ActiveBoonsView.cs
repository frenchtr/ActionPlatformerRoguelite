using System.Collections.Generic;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons
{
    public class ActiveBoonsView : MonoBehaviour, IActiveBoonsView
    {
        [SerializeField]
        private float iconSize = 56f;

        [SerializeField]
        private float spacing = 4f;

        [SerializeField]
        private Sprite plateSprite;

        [SerializeField]
        private TMP_FontAsset fontAsset;

        private readonly List<Slot> pool = new();
        private readonly List<BoonIconState> shown = new();
        private int slotsPerRow = 1;
        private int highlighted = -1;
        private TMP_Text inspectPrompt;

        public int VisibleCount => this.shown.Count;

        public int SlotsPerRow => this.slotsPerRow;

        public bool TryGetSlotRect(int index, out RectTransform rect)
        {
            if (index < 0 || index >= this.shown.Count || index >= this.pool.Count)
            {
                rect = null;
                return false;
            }

            rect = this.pool[index].Rect;
            return rect != null;
        }

        public bool TryGetSlotState(int index, out BoonIconState state)
        {
            if (index < 0 || index >= this.shown.Count)
            {
                state = default;
                return false;
            }

            state = this.shown[index];
            return true;
        }

        public void SetHighlighted(int index)
        {
            this.highlighted = index;
            for (var i = 0; i < this.pool.Count; i++)
            {
                this.ApplyHighlight(this.pool[i], i == index && i < this.shown.Count);
            }
        }

        public void SetInspectPrompt(string prompt)
        {
            this.EnsurePrompt();
            if (this.inspectPrompt == null)
            {
                return;
            }

            var shownPrompt = !string.IsNullOrEmpty(prompt);
            this.inspectPrompt.gameObject.SetActive(shownPrompt);
            if (shownPrompt)
            {
                this.inspectPrompt.text = prompt;
            }
        }

        public void Show(IReadOnlyList<BoonIconState> icons)
        {
            var count = icons?.Count ?? 0;
            this.EnsurePool(count);
            this.shown.Clear();

            var rowWidth = this.RowWidth();
            this.slotsPerRow = ActiveBoonsLayout.SlotsPerRow(rowWidth, this.iconSize, this.spacing);
            var stride = this.iconSize + this.spacing;
            var root = (RectTransform)this.transform;
            root.sizeDelta = new Vector2(
                root.sizeDelta.x,
                ActiveBoonsLayout.BandHeight(count, this.slotsPerRow, this.iconSize, this.spacing));

            for (var i = 0; i < count; i++)
            {
                var slot = this.pool[i];
                var state = icons[i];
                this.shown.Add(state);
                var placement = ActiveBoonsLayout.Place(i, this.slotsPerRow);
                slot.Root.SetActive(true);
                slot.Icon.sprite = state.Icon;
                slot.Icon.enabled = state.Icon != null;
                slot.Frame.color = state.ShowRarity
                    ? BoonRarityColors.For(state.Rarity)
                    : Color.white;
                slot.Frame.enabled = state.ShowRarity;
                slot.Count.text = state.RankCap > 0
                    ? state.StackCount + "/" + state.RankCap
                    : state.StackCount.ToString();
                slot.Rect.anchorMin = new Vector2(0f, 1f);
                slot.Rect.anchorMax = new Vector2(0f, 1f);
                slot.Rect.pivot = new Vector2(0f, 1f);
                slot.Rect.sizeDelta = new Vector2(this.iconSize, this.iconSize);
                this.ApplyPlateSize(slot);
                slot.Rect.anchoredPosition = new Vector2(
                    placement.Column * stride,
                    -placement.Row * stride);
            }

            for (var i = count; i < this.pool.Count; i++)
            {
                this.pool[i].Root.SetActive(false);
            }

            if (this.highlighted >= count)
            {
                this.highlighted = -1;
            }

            this.SetHighlighted(this.highlighted);
        }

        private float RowWidth()
        {
            var root = (RectTransform)this.transform;
            if (root.rect.width > 1f)
            {
                return root.rect.width;
            }

            var parent = root.parent as RectTransform;
            if (parent != null && parent.rect.width > 1f)
            {
                return Mathf.Max(1f, parent.rect.width - 32f);
            }

            return 768f;
        }

        private void EnsurePool(int count)
        {
            while (this.pool.Count < count)
            {
                this.pool.Add(this.CreateSlot(this.pool.Count));
            }
        }

        private Slot CreateSlot(int index)
        {
            var root = new GameObject($"OfferingIcon{index}", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(this.transform, false);

            var icon = CreateImage(root.transform, "Icon", Image.Type.Simple);
            icon.preserveAspect = true;
            var iconRect = icon.rectTransform;
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(3f, 3f);
            iconRect.offsetMax = new Vector2(-3f, -3f);

            var frame = CreateImage(root.transform, "Frame", Image.Type.Simple);
            frame.transform.SetAsFirstSibling();
            frame.enabled = false;

            var plate = CreateImage(root.transform, "CountPlate", Image.Type.Simple);
            plate.sprite = this.plateSprite;
            plate.enabled = this.plateSprite != null;
            plate.color = DialogChromePalette.Option;
            var plateRect = plate.rectTransform;
            plateRect.anchorMin = new Vector2(1f, 0f);
            plateRect.anchorMax = new Vector2(1f, 0f);
            plateRect.pivot = new Vector2(1f, 0f);
            plateRect.sizeDelta = this.PlateSize();
            plateRect.anchoredPosition = new Vector2(-1f, 1f);

            var countObject = new GameObject("Count", typeof(RectTransform));
            var countRect = (RectTransform)countObject.transform;
            countRect.SetParent(root.transform, false);
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.sizeDelta = this.PlateSize();
            countRect.anchoredPosition = new Vector2(-1f, 1f);
            var count = countObject.AddComponent<TextMeshProUGUI>();
            var font = this.fontAsset != null ? this.fontAsset : TMP_Settings.defaultFontAsset;
            count.font = font;
            count.fontStyle = FontStyles.Bold;
            count.fontSize = UiTypeScale.StackCount;
            count.alignment = TextAlignmentOptions.Center;
            count.extraPadding = true;
            if (font != null)
            {
                count.fontSharedMaterial = font.material;
                count.outlineWidth = 0.25f;
                count.outlineColor = DialogChromePalette.EmberDeep;
            }

            count.raycastTarget = false;
            count.color = DialogChromePalette.Ink;
            count.text = "1";

            var outline = frame.gameObject.AddComponent<Outline>();
            outline.effectColor = DialogChromePalette.Ember;
            outline.effectDistance = new Vector2(2f, 2f);
            outline.enabled = false;

            return new Slot(root, rect, frame, icon, count, outline);
        }

        private Vector2 PlateSize()
        {
            return new Vector2(
                Mathf.Max(22f, this.iconSize * 0.5f),
                Mathf.Max(18f, this.iconSize * 0.42f));
        }

        private void ApplyPlateSize(Slot slot)
        {
            var size = this.PlateSize();
            if (slot.Count != null)
            {
                slot.Count.rectTransform.sizeDelta = size;
            }

            var plate = slot.Root != null ? slot.Root.transform.Find("CountPlate") as RectTransform : null;
            if (plate != null)
            {
                plate.sizeDelta = size;
            }
        }

        private void ApplyHighlight(Slot slot, bool on)
        {
            if (slot.Outline != null)
            {
                slot.Outline.enabled = on;
            }
        }

        private void EnsurePrompt()
        {
            if (this.inspectPrompt != null)
            {
                return;
            }

            var promptObject = new GameObject("InspectPrompt", typeof(RectTransform));
            var promptRect = (RectTransform)promptObject.transform;
            promptRect.SetParent(this.transform, false);
            promptRect.anchorMin = new Vector2(1f, 1f);
            promptRect.anchorMax = new Vector2(1f, 1f);
            promptRect.pivot = new Vector2(1f, 1f);
            promptRect.sizeDelta = new Vector2(36f, 28f);
            promptRect.anchoredPosition = new Vector2(0f, 0f);
            this.inspectPrompt = promptObject.AddComponent<TextMeshProUGUI>();
            var font = this.fontAsset != null ? this.fontAsset : TMP_Settings.defaultFontAsset;
            this.inspectPrompt.font = font;
            this.inspectPrompt.fontSize = UiTypeScale.Chip;
            this.inspectPrompt.alignment = TextAlignmentOptions.MidlineRight;
            this.inspectPrompt.color = DialogChromePalette.Ink;
            this.inspectPrompt.raycastTarget = false;
            promptObject.SetActive(false);
        }

        private static Image CreateImage(Transform parent, string name, Image.Type type)
        {
            var imageObject = new GameObject(name, typeof(RectTransform));
            var imageRect = (RectTransform)imageObject.transform;
            imageRect.SetParent(parent, false);
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = Vector2.zero;
            imageRect.offsetMax = Vector2.zero;
            var image = imageObject.AddComponent<Image>();
            image.type = type;
            image.color = Color.white;
            image.raycastTarget = false;
            return image;
        }

        private readonly struct Slot
        {
            public Slot(GameObject root, RectTransform rect, Image frame, Image icon, TMP_Text count, Outline outline)
            {
                this.Root = root;
                this.Rect = rect;
                this.Frame = frame;
                this.Icon = icon;
                this.Count = count;
                this.Outline = outline;
            }

            public GameObject Root { get; }

            public RectTransform Rect { get; }

            public Image Frame { get; }

            public Image Icon { get; }

            public TMP_Text Count { get; }

            public Outline Outline { get; }
        }
    }
}
