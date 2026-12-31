using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Makes controller/keyboard focus obvious by brightening a fill and/or enabling an outline.
    /// Place on the same GameObject as the <see cref="Selectable"/> that receives focus.
    /// Prefer <see cref="Selectable.transition"/> = None when tinting the same graphic ColorTint would fight.
    /// </summary>
    public sealed class SelectableFocusChrome : MonoBehaviour,
        ISelectHandler,
        IDeselectHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        [SerializeField]
        private Graphic fill;

        [SerializeField]
        private Outline outline;

        [SerializeField]
        private Color normalFillTint = Color.white;

        [SerializeField]
        private Color hoveredFillTint = new(1.2f, 1.22f, 1.28f, 1f);

        [SerializeField]
        private Color selectedFillTint = new(1.55f, 1.4f, 0.7f, 1f);

        [SerializeField]
        private Color hoveredOutline = new(0.78f, 0.82f, 0.92f, 0.95f);

        [SerializeField]
        private Color selectedOutline = new(1f, 0.86f, 0.28f, 1f);

        [SerializeField]
        private Vector2 hoveredOutlineDistance = new(3f, 3f);

        [SerializeField]
        private Vector2 selectedOutlineDistance = new(5f, 5f);

        private bool selected;
        private bool hovered;
        private Color cachedFillColor;
        private bool hasCachedFill;

        private void Awake()
        {
            this.CacheFill();
            if (this.outline != null)
            {
                this.outline.enabled = false;
            }
        }

        private void OnEnable()
        {
            this.CacheFill();
            this.Apply();
        }

        private void OnDisable()
        {
            this.selected = false;
            this.hovered = false;
            this.Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            this.selected = true;
            this.Apply();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            this.selected = false;
            this.hovered = false;
            this.Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            this.hovered = true;
            this.Apply();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            this.hovered = false;
            this.Apply();
        }

        private void CacheFill()
        {
            if (this.fill == null || this.hasCachedFill)
            {
                return;
            }

            this.cachedFillColor = this.fill.color;
            this.hasCachedFill = true;
        }

        private void Apply()
        {
            this.CacheFill();

            if (this.fill != null && this.hasCachedFill)
            {
                var tint = this.normalFillTint;
                if (this.selected)
                {
                    tint = this.selectedFillTint;
                }
                else if (this.hovered)
                {
                    tint = this.hoveredFillTint;
                }

                this.fill.color = Multiply(this.cachedFillColor, tint);
            }

            if (this.outline != null)
            {
                var show = this.selected || this.hovered;
                this.outline.enabled = show;
                if (show)
                {
                    this.outline.effectColor = this.selected ? this.selectedOutline : this.hoveredOutline;
                    this.outline.effectDistance = this.selected
                        ? this.selectedOutlineDistance
                        : this.hoveredOutlineDistance;
                }
            }
        }

        private static Color Multiply(Color a, Color b)
        {
            return new Color(a.r * b.r, a.g * b.g, a.b * b.b, Mathf.Clamp01(a.a * b.a));
        }
    }
}
