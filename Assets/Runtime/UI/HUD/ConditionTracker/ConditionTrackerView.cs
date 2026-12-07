using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ConditionTracker
{
    public class ConditionTrackerView : MonoBehaviour, IConditionTrackerView
    {
        [SerializeField]
        private RectTransform positiveColumn;

        [SerializeField]
        private RectTransform negativeColumn;

        [SerializeField]
        private Sprite plateSprite;

        [SerializeField]
        private TMP_FontAsset fontAsset;

        [SerializeField]
        private Sprite cooldownOverlaySprite;

        [SerializeField]
        private float iconSize = 36f;

        [SerializeField]
        private float spacing = 4f;

        private readonly List<Slot> pool = new();
        private readonly List<LiveIcon> live = new();
        private float shownAt;

        public void Show(IReadOnlyList<ConditionIconState> positive, IReadOnlyList<ConditionIconState> negative)
        {
            this.shownAt = Time.time;
            var positiveCount = positive?.Count ?? 0;
            var negativeCount = negative?.Count ?? 0;
            this.EnsurePool(positiveCount + negativeCount);

            var slotsPerRow = this.ResolveSlotsPerRow();
            var stride = this.iconSize + this.spacing;
            this.live.Clear();
            var poolIndex = 0;
            poolIndex = this.PlaceSide(
                positive,
                positiveCount,
                this.positiveColumn,
                growFromLeft: true,
                slotsPerRow,
                stride,
                poolIndex);
            poolIndex = this.PlaceSide(
                negative,
                negativeCount,
                this.negativeColumn,
                growFromLeft: false,
                slotsPerRow,
                stride,
                poolIndex);

            for (var i = poolIndex; i < this.pool.Count; i++)
            {
                this.pool[i].Root.SetActive(false);
            }
        }

        private void Update()
        {
            if (this.live.Count == 0)
            {
                return;
            }

            var elapsed = Time.time - this.shownAt;
            for (var i = 0; i < this.live.Count; i++)
            {
                var entry = this.live[i];
                var remaining = Mathf.Max(0f, entry.Remaining - elapsed);
                entry.Fill.fillAmount = ElapsedFill(remaining, entry.Duration);
            }
        }

        private int PlaceSide(
            IReadOnlyList<ConditionIconState> icons,
            int count,
            RectTransform column,
            bool growFromLeft,
            int slotsPerRow,
            float stride,
            int poolIndex)
        {
            if (column == null || icons == null)
            {
                return poolIndex;
            }

            for (var i = 0; i < count; i++)
            {
                var slot = this.pool[poolIndex];
                poolIndex++;
                var state = icons[i];
                slot.Root.SetActive(true);
                slot.Rect.SetParent(column, false);
                slot.Rect.sizeDelta = new Vector2(this.iconSize, this.iconSize);

                var placement = ConditionTrackerLayout.Place(i, slotsPerRow);
                if (growFromLeft)
                {
                    slot.Rect.anchorMin = new Vector2(0f, 0f);
                    slot.Rect.anchorMax = new Vector2(0f, 0f);
                    slot.Rect.pivot = new Vector2(0f, 0f);
                    slot.Rect.anchoredPosition = new Vector2(
                        placement.ColumnFromOuter * stride,
                        placement.Row * stride);
                }
                else
                {
                    slot.Rect.anchorMin = new Vector2(1f, 0f);
                    slot.Rect.anchorMax = new Vector2(1f, 0f);
                    slot.Rect.pivot = new Vector2(1f, 0f);
                    slot.Rect.anchoredPosition = new Vector2(
                        -placement.ColumnFromOuter * stride,
                        placement.Row * stride);
                }

                slot.Icon.sprite = state.Icon != null ? state.Icon : this.plateSprite;
                slot.Icon.enabled = slot.Icon.sprite != null;
                slot.Cooldown.fillAmount = ElapsedFill(state.RemainingDuration, state.Duration);
                slot.Count.text = state.StackCount.ToString();
                this.live.Add(new LiveIcon(slot.Cooldown, state.RemainingDuration, state.Duration));
            }

            return poolIndex;
        }

        private int ResolveSlotsPerRow()
        {
            return ConditionTrackerLayout.SlotsPerRow(this.ColumnWidth(), this.iconSize, this.spacing);
        }

        private float ColumnWidth()
        {
            if (this.positiveColumn != null && this.positiveColumn.rect.width > 1f)
            {
                return this.positiveColumn.rect.width;
            }

            var root = (RectTransform)this.transform;
            if (root.rect.width > 1f)
            {
                return root.rect.width * 0.5f;
            }

            return 240f;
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
            var root = new GameObject($"ConditionIcon{index}", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(this.transform, false);

            // Always-on badge. The elapsed sweep starts empty, so without this the icon
            // is the only pixel and a transparent sprite reads as no condition.
            var backing = CreateImage(root.transform, "Backing", Image.Type.Simple, 1f);
            backing.sprite = this.cooldownOverlaySprite != null ? this.cooldownOverlaySprite : this.plateSprite;
            backing.color = new Color(0.05f, 0.05f, 0.05f, 0.92f);

            var icon = CreateImage(root.transform, "Icon", Image.Type.Simple, 1f);
            icon.preserveAspect = true;

            // Black radial grows with elapsed time. Same swipe as AbilityCooldown: origin at the top, counter-clockwise.
            var cooldown = CreateImage(root.transform, "Cooldown", Image.Type.Filled, 1f);
            cooldown.sprite = this.cooldownOverlaySprite != null ? this.cooldownOverlaySprite : this.plateSprite;
            cooldown.color = new Color(0f, 0f, 0f, 0.9f);
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = (int)Image.Origin360.Top;
            cooldown.fillClockwise = false;
            cooldown.fillAmount = 0f;

            var plate = CreateImage(root.transform, "CountPlate", Image.Type.Simple, 1f);
            plate.sprite = this.plateSprite;
            plate.color = new Color(0f, 0f, 0f, 0.82f);
            var plateRect = plate.rectTransform;
            plateRect.anchorMin = new Vector2(1f, 0f);
            plateRect.anchorMax = new Vector2(1f, 0f);
            plateRect.pivot = new Vector2(1f, 0f);
            plateRect.sizeDelta = new Vector2(18f, 16f);
            plateRect.anchoredPosition = new Vector2(-1f, 1f);

            var countObject = new GameObject("Count", typeof(RectTransform));
            var countRect = (RectTransform)countObject.transform;
            countRect.SetParent(root.transform, false);
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.sizeDelta = new Vector2(18f, 16f);
            countRect.anchoredPosition = new Vector2(-1f, 1f);
            var count = countObject.AddComponent<TextMeshProUGUI>();
            var font = this.fontAsset != null ? this.fontAsset : TMP_Settings.defaultFontAsset;
            count.font = font;
            count.fontStyle = FontStyles.Bold;
            count.fontSize = 13f;
            count.alignment = TextAlignmentOptions.Center;
            count.extraPadding = true;
            if (font != null)
            {
                count.fontSharedMaterial = font.material;
                count.outlineWidth = 0.25f;
                count.outlineColor = Color.black;
            }
            count.raycastTarget = false;
            count.color = Color.white;
            count.text = "1";

            return new Slot(root, rect, icon, cooldown, count);
        }

        private static Image CreateImage(Transform parent, string name, Image.Type type, float alpha)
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
            image.color = new Color(1f, 1f, 1f, alpha);
            image.raycastTarget = false;
            return image;
        }

        internal static float ElapsedFill(float remaining, float duration)
        {
            if (duration <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(1f - (remaining / duration));
        }

        private readonly struct LiveIcon
        {
            public LiveIcon(Image fill, float remaining, float duration)
            {
                this.Fill = fill;
                this.Remaining = remaining;
                this.Duration = duration;
            }

            public Image Fill { get; }

            public float Remaining { get; }

            public float Duration { get; }
        }

        private sealed class Slot
        {
            public Slot(GameObject root, RectTransform rect, Image icon, Image cooldown, TMP_Text count)
            {
                this.Root = root;
                this.Rect = rect;
                this.Icon = icon;
                this.Cooldown = cooldown;
                this.Count = count;
            }

            public GameObject Root { get; }

            public RectTransform Rect { get; }

            public Image Icon { get; }

            public Image Cooldown { get; }

            public TMP_Text Count { get; }
        }
    }
}
