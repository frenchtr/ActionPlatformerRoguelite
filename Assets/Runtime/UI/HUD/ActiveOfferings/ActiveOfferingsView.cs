using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings
{
    public class ActiveOfferingsView : MonoBehaviour, IActiveOfferingsView
    {
        [SerializeField]
        private float iconSize = 36f;

        [SerializeField]
        private float spacing = 4f;

        private readonly List<Image> pool = new();

        public void Show(IReadOnlyList<Sprite> icons)
        {
            var count = icons?.Count ?? 0;
            this.EnsurePool(count);

            var rowWidth = this.RowWidth();
            var slotsPerRow = ActiveOfferingsLayout.SlotsPerRow(rowWidth, this.iconSize, this.spacing);
            var stride = this.iconSize + this.spacing;
            var root = (RectTransform)this.transform;
            root.sizeDelta = new Vector2(
                root.sizeDelta.x,
                ActiveOfferingsLayout.BandHeight(count, slotsPerRow, this.iconSize, this.spacing));

            for (var i = 0; i < count; i++)
            {
                var image = this.pool[i];
                var rect = image.rectTransform;
                var placement = ActiveOfferingsLayout.Place(i, slotsPerRow);
                image.gameObject.SetActive(true);
                image.sprite = icons[i];
                image.enabled = icons[i] != null;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(this.iconSize, this.iconSize);
                rect.anchoredPosition = new Vector2(
                    placement.Column * stride,
                    -placement.Row * stride);
            }

            for (var i = count; i < this.pool.Count; i++)
            {
                this.pool[i].gameObject.SetActive(false);
            }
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
                this.pool.Add(this.CreateIcon(this.pool.Count));
            }
        }

        private Image CreateIcon(int index)
        {
            var iconObject = new GameObject($"OfferingIcon{index}", typeof(RectTransform));
            var rect = (RectTransform)iconObject.transform;
            rect.SetParent(this.transform, false);
            var image = iconObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            return image;
        }
    }
}
