using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style
{
    /// <summary>
    /// Hover and select treatment for a choice row: hairline stroke, ember accent,
    /// and ink that brightens when the row is chosen. Attention holds that chosen
    /// look while a prompt is waiting, without a hover or selection.
    /// </summary>
    public sealed class DialogOptionChrome : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField]
        private Image stroke;

        [SerializeField]
        private Image accent;

        [SerializeField]
        private Image chip;

        [SerializeField]
        private TMP_Text title;

        [SerializeField]
        private TMP_Text chipLabel;

        private bool selected;

        private bool hovered;

        private bool attention;

        private void OnEnable()
        {
            this.Apply();
        }

        public void Refresh()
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

        public void SetAttention(bool value)
        {
            this.attention = value;
            this.Apply();
        }

        internal Image StrokeImage => this.stroke;

        internal Image AccentImage => this.accent;

        internal Image ChipImage => this.chip;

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
            var button = this.GetComponent<Button>();
            var enabled = button == null || button.interactable;
            var emphasized = this.selected || this.attention;
            var showStroke = enabled && (emphasized || this.hovered);
            if (this.stroke != null)
            {
                this.stroke.gameObject.SetActive(showStroke);
                this.stroke.color = emphasized ? DialogChromePalette.Ember : DialogChromePalette.Hairline;
            }

            if (this.accent != null)
            {
                this.accent.color = emphasized && enabled
                    ? DialogChromePalette.Ember
                    : DialogChromePalette.Option;
            }

            if (this.title != null)
            {
                this.title.color = emphasized && enabled
                    ? DialogChromePalette.Ink
                    : DialogChromePalette.InkDim;
            }

            if (this.chip != null)
            {
                if (!enabled)
                {
                    this.chip.color = DialogChromePalette.Hairline;
                }
                else if (emphasized)
                {
                    this.chip.color = DialogChromePalette.Ember;
                }
                else
                {
                    this.chip.color = DialogChromePalette.EmberDeep;
                }
            }

            if (this.chipLabel != null)
            {
                this.chipLabel.color = enabled ? DialogChromePalette.Ink : DialogChromePalette.InkDim;
            }
        }
    }
}
