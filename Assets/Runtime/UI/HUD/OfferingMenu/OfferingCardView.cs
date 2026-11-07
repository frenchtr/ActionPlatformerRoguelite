using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.OfferingMenu
{
    [Serializable]
    public sealed class OfferingCardView
    {
        [SerializeField]
        private Button button;
        [SerializeField]
        private Image iconImage;
        [SerializeField]
        private TMP_Text titleText;
        [SerializeField]
        private TMP_Text descriptionText;

        public Button Button => this.button;

        public void Bind(OfferingPresentation presentation)
        {
            if (this.titleText != null)
            {
                this.titleText.text = presentation.Title ?? string.Empty;
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.text = presentation.Description ?? string.Empty;
            }

            if (this.iconImage != null)
            {
                this.iconImage.sprite = presentation.Icon;
                this.iconImage.enabled = presentation.Icon != null;
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (this.button != null)
            {
                this.button.interactable = interactable;
            }
        }
    }
}
