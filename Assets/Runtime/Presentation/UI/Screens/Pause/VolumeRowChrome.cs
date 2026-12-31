using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    /// <summary>
    /// Lights a volume row when its slider has focus. The handle tint alone stays
    /// white in every slider state, so a controller cannot tell which bus is selected.
    /// </summary>
    public sealed class VolumeRowChrome : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField]
        private Image plate;

        [SerializeField]
        private Image accent;

        [SerializeField]
        private Image handle;

        [SerializeField]
        private TMP_Text label;

        [SerializeField]
        private TMP_Text readout;

        private bool selected;

        private bool hovered;

        private void OnEnable()
        {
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

        private void Apply()
        {
            var slider = this.GetComponent<Slider>();
            var enabled = slider == null || slider.interactable;
            var chosen = enabled && (this.selected || this.hovered);
            var focused = enabled && this.selected;

            if (this.plate != null)
            {
                this.plate.gameObject.SetActive(chosen);
                this.plate.color = focused
                    ? DialogChromePalette.OptionSelected
                    : DialogChromePalette.OptionHover;
            }

            if (this.accent != null)
            {
                this.accent.gameObject.SetActive(chosen);
                this.accent.color = focused
                    ? DialogChromePalette.Ember
                    : DialogChromePalette.Hairline;
            }

            if (this.handle != null)
            {
                this.handle.color = focused
                    ? DialogChromePalette.Ember
                    : DialogChromePalette.Ink;
            }

            if (this.label != null)
            {
                this.label.color = focused
                    ? DialogChromePalette.Ink
                    : DialogChromePalette.InkDim;
            }

            if (this.readout != null)
            {
                this.readout.color = focused
                    ? DialogChromePalette.Ember
                    : DialogChromePalette.Ink;
            }
        }
    }
}
