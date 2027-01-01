using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs.EventDialog
{
    /// <summary>
    /// Hover and focus target for one Trade plate. Submit does not Accept or Leave.
    /// </summary>
    public sealed class TradeBoonPlate : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        private Outline outline;
        private bool hovered;
        private bool selected;

        public event Action<TradeBoonPlate> Hovered;

        public event Action<TradeBoonPlate> Unhovered;

        public event Action<TradeBoonPlate> Selected;

        public bool IsHovered => this.hovered;

        public RectTransform Rect => (RectTransform)this.transform;

        public void Bind(Outline plateOutline)
        {
            this.outline = plateOutline;
            this.RefreshChrome();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            this.hovered = true;
            this.RefreshChrome();
            this.Hovered?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            this.hovered = false;
            this.RefreshChrome();
            this.Unhovered?.Invoke(this);
        }

        public void OnSelect(BaseEventData eventData)
        {
            this.selected = true;
            this.RefreshChrome();
            this.Selected?.Invoke(this);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            this.selected = false;
            this.RefreshChrome();
        }

        private void OnDisable()
        {
            this.hovered = false;
            this.selected = false;
            this.RefreshChrome();
        }

        private void RefreshChrome()
        {
            if (this.outline != null)
            {
                this.outline.enabled = this.hovered || this.selected;
            }
        }
    }
}
