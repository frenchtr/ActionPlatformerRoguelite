using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.FloatingText
{
    public sealed class FloatingTextView : MonoBehaviour, IFloatingTextView
    {
        [SerializeField]
        private GameObject template;

        [SerializeField]
        private float riseDistance = 48f;

        [SerializeField]
        private Vector2 staggerStep = new(80f, 0f);

        [SerializeField]
        private TweenSettings motionSettings = new(0.65f, Ease.OutQuad);

        private readonly List<Entry> pool = new();

        private readonly List<int> occupiedLanes = new();

        public void Show(Vector2 canvasPoint, string label, FloatingTextStyle style, object stackKey)
        {
            if (this.template == null || style == null)
            {
                return;
            }

            var entry = this.Rent();
            entry.Token++;
            var token = entry.Token;
            var lane = this.LowestFreeLane(stackKey);
            var origin = canvasPoint + FloatingTextStack.Offset(lane, this.staggerStep);
            entry.StackKey = stackKey;
            entry.Lane = lane;
            entry.Text.text = label ?? string.Empty;
            style.Apply(entry.Text);
            entry.Text.raycastTarget = false;
            entry.Rect.anchoredPosition = origin;
            entry.Group.alpha = 1f;
            entry.Group.blocksRaycasts = false;
            entry.Group.interactable = false;
            entry.Root.SetActive(true);
            this.Stop(entry);

            var end = origin + Vector2.up * this.riseDistance;
            entry.Motion = Sequence.Create()
                .Group(Tween.UIAnchoredPosition(entry.Rect, end, this.motionSettings))
                .Group(Tween.Alpha(entry.Group, 0f, this.motionSettings))
                .OnComplete(this, view => view.Release(entry, token));
        }

        internal void Complete(object stackKey, int lane)
        {
            for (var i = 0; i < this.pool.Count; i++)
            {
                var entry = this.pool[i];
                if (entry.Root == null || !entry.Root.activeSelf)
                {
                    continue;
                }

                if (!ReferenceEquals(entry.StackKey, stackKey) || entry.Lane != lane)
                {
                    continue;
                }

                if (entry.Motion.isAlive)
                {
                    entry.Motion.Complete();
                }

                return;
            }
        }

        private void OnDisable()
        {
            for (var i = 0; i < this.pool.Count; i++)
            {
                var entry = this.pool[i];
                entry.Token++;
                entry.StackKey = null;
                this.Stop(entry);
                if (entry.Root != null)
                {
                    entry.Root.SetActive(false);
                }
            }
        }

        private Entry Rent()
        {
            for (var i = 0; i < this.pool.Count; i++)
            {
                var pooled = this.pool[i];
                if (pooled.Root != null && !pooled.Root.activeSelf)
                {
                    return pooled;
                }
            }

            var clone = Object.Instantiate(this.template, this.transform);
            clone.name = "Number";
            var created = new Entry(clone);
            this.pool.Add(created);
            return created;
        }

        private int LowestFreeLane(object stackKey)
        {
            if (stackKey == null)
            {
                return 0;
            }

            this.occupiedLanes.Clear();
            for (var i = 0; i < this.pool.Count; i++)
            {
                var entry = this.pool[i];
                if (entry.Root == null || !entry.Root.activeSelf || !ReferenceEquals(entry.StackKey, stackKey))
                {
                    continue;
                }

                this.occupiedLanes.Add(entry.Lane);
            }

            return FloatingTextStack.LowestFreeLane(this.occupiedLanes);
        }

        private void Release(Entry entry, int token)
        {
            if (entry.Token != token || entry.Root == null)
            {
                return;
            }

            entry.StackKey = null;
            entry.Root.SetActive(false);
        }

        private void Stop(Entry entry)
        {
            if (entry.Motion.isAlive)
            {
                entry.Motion.Stop();
            }
        }

        private sealed class Entry
        {
            public Entry(GameObject root)
            {
                this.Root = root;
                this.Rect = root.GetComponent<RectTransform>();
                this.Group = root.GetComponent<CanvasGroup>();
                this.Text = root.GetComponent<TMP_Text>();
            }

            public GameObject Root { get; }

            public RectTransform Rect { get; }

            public CanvasGroup Group { get; }

            public TMP_Text Text { get; }

            public int Token { get; set; }

            public object StackKey { get; set; }

            public int Lane { get; set; }

            public Sequence Motion { get; set; }
        }
    }
}
