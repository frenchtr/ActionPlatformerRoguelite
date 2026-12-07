using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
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
        [SerializeField]
        private Button rerollButton;

        public Button Button => this.button;

        public Button RerollButton => this.rerollButton;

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

        public void SetRerollAvailable(bool available, bool interactable)
        {
            if (this.rerollButton == null)
            {
                return;
            }

            this.rerollButton.gameObject.SetActive(available);
            this.rerollButton.interactable = available && interactable;
        }
    }
}
