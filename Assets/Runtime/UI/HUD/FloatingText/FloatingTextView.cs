using System.Collections.Generic;
using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText
{
    public sealed class FloatingTextView : MonoBehaviour, IFloatingTextView
    {
        [SerializeField]
        private GameObject template;

        [SerializeField]
        private float riseDistance = 48f;

        [SerializeField]
        private TweenSettings motionSettings = new(0.65f, Ease.OutQuad);

        private readonly List<Entry> pool = new();

        public static Color ColorFor(FloatingTextKind kind)
        {
            return kind == FloatingTextKind.Damage
                ? DialogChromePalette.Ember
                : DialogChromePalette.Ink;
        }

        public void Show(Vector2 canvasPoint, string label, FloatingTextKind kind)
        {
            if (this.template == null)
            {
                return;
            }

            var entry = this.Rent();
            entry.Token++;
            var token = entry.Token;
            entry.Text.text = label ?? string.Empty;
            entry.Text.color = ColorFor(kind);
            entry.Text.raycastTarget = false;
            entry.Rect.anchoredPosition = canvasPoint;
            entry.Group.alpha = 1f;
            entry.Group.blocksRaycasts = false;
            entry.Group.interactable = false;
            entry.Root.SetActive(true);
            this.Stop(entry);

            var end = canvasPoint + Vector2.up * this.riseDistance;
            entry.Motion = Sequence.Create()
                .Group(Tween.UIAnchoredPosition(entry.Rect, end, this.motionSettings))
                .Group(Tween.Alpha(entry.Group, 0f, this.motionSettings))
                .OnComplete(this, view => view.Release(entry, token));
        }

        private void OnDisable()
        {
            for (var i = 0; i < this.pool.Count; i++)
            {
                var entry = this.pool[i];
                entry.Token++;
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

        private void Release(Entry entry, int token)
        {
            if (entry.Token != token || entry.Root == null)
            {
                return;
            }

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

            public Sequence Motion { get; set; }
        }
    }
}
