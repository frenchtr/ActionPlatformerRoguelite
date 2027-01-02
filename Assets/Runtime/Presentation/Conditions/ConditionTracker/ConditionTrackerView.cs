using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker
{
    public class ConditionTrackerView : MonoBehaviour, IConditionTrackerView
    {
        [SerializeField]
        private RectTransform positiveColumn;

        [SerializeField]
        private RectTransform negativeColumn;

        [SerializeField]
        private ConditionIconView iconPrefab;

        [SerializeField]
        private float spacing = 4f;

        [SerializeField]
        private Vector2 iconSizeOverride;

        private readonly List<ConditionIconView> pool = new();
        private readonly List<LiveIcon> live = new();
        private float shownAt;
        private bool missingPrefabLogged;

        public int VisibleCount => this.live.Count;

        public bool TryGetIcon(int index, out RectTransform rect, out ConditionIconState state)
        {
            if (index < 0 || index >= this.live.Count)
            {
                rect = null;
                state = default;
                return false;
            }

            var entry = this.live[index];
            rect = entry.Icon != null ? entry.Icon.Rect : null;
            state = entry.State;
            return rect != null;
        }

        private void Awake()
        {
            if (this.GetComponent<ConditionTrackerInteraction>() == null)
            {
                this.gameObject.AddComponent<ConditionTrackerInteraction>();
            }
        }

        public void Show(IReadOnlyList<ConditionIconState> positive, IReadOnlyList<ConditionIconState> negative)
        {
            this.shownAt = Time.time;
            var positiveCount = positive?.Count ?? 0;
            var negativeCount = negative?.Count ?? 0;
            this.EnsurePool(positiveCount + negativeCount);

            var size = this.IconSize;
            var slotsPerRow = this.ResolveSlotsPerRow(size.x);
            var strideX = size.x + this.spacing;
            var strideY = size.y + this.spacing;
            this.live.Clear();
            var poolIndex = 0;
            poolIndex = this.PlaceSide(
                positive,
                positiveCount,
                this.positiveColumn,
                growFromLeft: true,
                slotsPerRow,
                strideX,
                strideY,
                size,
                poolIndex);
            poolIndex = this.PlaceSide(
                negative,
                negativeCount,
                this.negativeColumn,
                growFromLeft: false,
                slotsPerRow,
                strideX,
                strideY,
                size,
                poolIndex);

            for (var i = poolIndex; i < this.pool.Count; i++)
            {
                this.pool[i].gameObject.SetActive(false);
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
                entry.Icon.SetElapsedFill(ElapsedFill(remaining, entry.Duration));
            }
        }

        private int PlaceSide(
            IReadOnlyList<ConditionIconState> icons,
            int count,
            RectTransform column,
            bool growFromLeft,
            int slotsPerRow,
            float strideX,
            float strideY,
            Vector2 size,
            int poolIndex)
        {
            if (column == null || icons == null)
            {
                return poolIndex;
            }

            for (var i = 0; i < count; i++)
            {
                if (poolIndex >= this.pool.Count)
                {
                    break;
                }

                var slot = this.pool[poolIndex];
                poolIndex++;
                var state = icons[i];
                slot.gameObject.SetActive(true);
                var rect = slot.Rect;
                rect.SetParent(column, false);
                rect.sizeDelta = size;

                var placement = ConditionTrackerLayout.Place(i, slotsPerRow);
                if (growFromLeft)
                {
                    rect.anchorMin = new Vector2(0f, 0f);
                    rect.anchorMax = new Vector2(0f, 0f);
                    rect.pivot = new Vector2(0f, 0f);
                    rect.anchoredPosition = new Vector2(
                        placement.ColumnFromOuter * strideX,
                        placement.Row * strideY);
                }
                else
                {
                    rect.anchorMin = new Vector2(1f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(1f, 0f);
                    rect.anchoredPosition = new Vector2(
                        -placement.ColumnFromOuter * strideX,
                        placement.Row * strideY);
                }

                slot.Present(state.Icon, state.StackCount, ElapsedFill(state.RemainingDuration, state.Duration));
                this.live.Add(new LiveIcon(slot, state, state.RemainingDuration, state.Duration));
            }

            return poolIndex;
        }

        private int ResolveSlotsPerRow(float iconWidth)
        {
            return ConditionTrackerLayout.SlotsPerRow(this.ColumnWidth(), iconWidth, this.spacing);
        }

        private Vector2 IconSize
        {
            get
            {
                if (this.iconSizeOverride.x > 1f && this.iconSizeOverride.y > 1f)
                {
                    return this.iconSizeOverride;
                }

                if (this.iconPrefab != null)
                {
                    var size = this.iconPrefab.Rect.sizeDelta;
                    if (size.x > 1f && size.y > 1f)
                    {
                        return size;
                    }
                }

                return new Vector2(36f, 36f);
            }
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
                var slot = this.CreateSlot(this.pool.Count);
                if (slot == null)
                {
                    return;
                }

                this.pool.Add(slot);
            }
        }

        private ConditionIconView CreateSlot(int index)
        {
            if (this.iconPrefab == null)
            {
                if (!this.missingPrefabLogged)
                {
                    this.missingPrefabLogged = true;
                    Debug.LogError("[ConditionTracker] Icon prefab is not assigned.", this);
                }

                return null;
            }

            var instance = Instantiate(this.iconPrefab, this.transform, false);
            instance.name = $"ConditionIcon{index}";
            instance.gameObject.SetActive(false);
            return instance;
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
            public LiveIcon(ConditionIconView icon, ConditionIconState state, float remaining, float duration)
            {
                this.Icon = icon;
                this.State = state;
                this.Remaining = remaining;
                this.Duration = duration;
            }

            public ConditionIconView Icon { get; }

            public ConditionIconState State { get; }

            public float Remaining { get; }

            public float Duration { get; }
        }
    }
}
