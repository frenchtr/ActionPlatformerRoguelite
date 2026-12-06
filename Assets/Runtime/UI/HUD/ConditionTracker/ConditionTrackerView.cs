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
                entry.Fill.fillAmount = Normalized(remaining, entry.Duration);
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
                slot.Fill.sprite = state.Icon != null ? state.Icon : this.plateSprite;
                slot.Fill.fillAmount = Normalized(state.RemainingDuration, state.Duration);
                slot.Count.text = state.StackCount.ToString();
                this.live.Add(new LiveIcon(slot.Fill, state.RemainingDuration, state.Duration));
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

            var icon = CreateImage(root.transform, "Icon", Image.Type.Simple, 1f);
            var fill = CreateImage(root.transform, "Fill", Image.Type.Filled, 0.85f);
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.color = new Color(1f, 1f, 1f, 0.92f);

            var countObject = new GameObject("Count", typeof(RectTransform));
            var countRect = (RectTransform)countObject.transform;
            countRect.SetParent(root.transform, false);
            countRect.anchorMin = Vector2.zero;
            countRect.anchorMax = Vector2.one;
            countRect.offsetMin = Vector2.zero;
            countRect.offsetMax = Vector2.zero;
            var count = countObject.AddComponent<TextMeshProUGUI>();
            count.font = this.fontAsset != null ? this.fontAsset : TMP_Settings.defaultFontAsset;
            count.fontSize = 14f;
            count.alignment = TextAlignmentOptions.BottomRight;
            count.raycastTarget = false;
            count.color = Color.white;
            count.text = "1";

            return new Slot(root, rect, icon, fill, count);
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

        private static float Normalized(float remaining, float duration)
        {
            if (duration <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(remaining / duration);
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
            public Slot(GameObject root, RectTransform rect, Image icon, Image fill, TMP_Text count)
            {
                this.Root = root;
                this.Rect = rect;
                this.Icon = icon;
                this.Fill = fill;
                this.Count = count;
            }

            public GameObject Root { get; }

            public RectTransform Rect { get; }

            public Image Icon { get; }

            public Image Fill { get; }

            public TMP_Text Count { get; }
        }
    }
}
