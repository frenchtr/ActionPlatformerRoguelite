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

            // The plate is a hint for the reroll binding. The card button confirms.
            _ = interactable;
            this.rerollButton.onClick.RemoveAllListeners();
            this.rerollButton.navigation = new Navigation { mode = Navigation.Mode.None };
            this.rerollButton.interactable = false;
            this.rerollButton.enabled = false;
            if (this.rerollButton.targetGraphic != null)
            {
                this.rerollButton.targetGraphic.raycastTarget = false;
            }

            this.rerollButton.gameObject.SetActive(available);
        }
    }
}
