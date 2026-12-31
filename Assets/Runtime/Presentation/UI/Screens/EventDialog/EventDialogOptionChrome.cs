using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog
{
    public sealed class EventDialogOptionChrome : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField]
        private Image stroke;

        [SerializeField]
        private Image accent;

        [SerializeField]
        private GameObject confirm;

        [SerializeField]
        private TMP_Text label;

        private bool selected;

        private bool hovered;

        private void OnEnable()
        {
            this.Apply();
        }

        public void SetSelected(bool value)
        {
            this.selected = value;
            if (!value)
            {
                this.hovered = false;
            }

            this.Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            this.SetSelected(true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            this.SetSelected(false);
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

        private void Apply()
        {
            var showStroke = this.selected || this.hovered;
            if (this.stroke != null)
            {
                this.stroke.gameObject.SetActive(showStroke);
                this.stroke.color = this.selected ? EventDialogPalette.Ember : EventDialogPalette.Hairline;
            }

            if (this.accent != null)
            {
                this.accent.color = this.selected ? EventDialogPalette.Ember : EventDialogPalette.Option;
            }

            if (this.confirm != null)
            {
                this.confirm.SetActive(this.selected);
            }

            if (this.label != null)
            {
                this.label.color = this.selected ? EventDialogPalette.Ink : EventDialogPalette.InkDim;
            }
        }
    }
}
